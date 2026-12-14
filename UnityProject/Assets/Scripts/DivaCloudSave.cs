using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// Local-first save with optional Cloudflare Worker synchronization.
public class DivaCloudSave : MonoBehaviour
{
    [Serializable] public class SaveData { public bool found = true; public int money = 120; public int inventory = 0; public int fame = 0; public int storyChapter = 0; public int defeatedRivals = 0; public int waterCount = 0; public int snackCount = 0; public int bagCount = 0; public int[] shopAffinity = new int[10]; public int debt = 0; public int revision = 0; }
    const string WorkerUrl = "https://diva-simulator-save.yavuz-1-3k.workers.dev/save"; // Set to the deployed HTTPS Worker URL ending in /save.
    const string IdKey = "diva_save_id";
    const string DataKey = "diva_save_data";
    static DivaCloudSave instance;
    string playerId;
    int revision;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("Diva Cloud Save");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DivaCloudSave>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        playerId = PlayerPrefs.GetString(IdKey, "");
        if (string.IsNullOrEmpty(playerId))
        {
            playerId = Guid.NewGuid().ToString("D");
            PlayerPrefs.SetString(IdKey, playerId);
            PlayerPrefs.Save();
        }
    }

    public static SaveData LoadLocal()
    {
        string json = PlayerPrefs.GetString(DataKey, "");
        if (string.IsNullOrEmpty(json)) return new SaveData { found = false };
        try { var data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData(); data.found = true; data.shopAffinity=NormalizeAffinity(data.shopAffinity); data.debt=Mathf.Clamp(data.debt,0,1000000); return data; }
        catch { return new SaveData(); }
    }

    public static void Save(int money, int inventory)
    {
        SaveData existing = LoadLocal();
        Save(money, inventory, existing.fame, existing.storyChapter, existing.defeatedRivals);
    }

    public static void Save(int money, int inventory, int fame, int storyChapter, int defeatedRivals)
    {
        SaveData existing=LoadLocal();
        Save(money,inventory,fame,storyChapter,defeatedRivals,existing.waterCount,existing.snackCount,existing.bagCount,existing.shopAffinity,existing.debt);
    }

    public static void Save(int money, int inventory, int fame, int storyChapter, int defeatedRivals, int waterCount, int snackCount, int bagCount)
    {
        SaveData existing=LoadLocal();
        Save(money,inventory,fame,storyChapter,defeatedRivals,waterCount,snackCount,bagCount,existing.shopAffinity,existing.debt);
    }

    public static void Save(int money, int inventory, int fame, int storyChapter, int defeatedRivals, int waterCount, int snackCount, int bagCount, int[] shopAffinity, int debt=0)
    {
        if (instance == null) Boot();
        var data = new SaveData { found = true, money = Mathf.Max(0, money), inventory = Mathf.Max(0, inventory), fame = Mathf.Max(0, fame), storyChapter = Mathf.Clamp(storyChapter,0,6), defeatedRivals = Mathf.Clamp(defeatedRivals, 0, 3), waterCount=Mathf.Max(0,waterCount), snackCount=Mathf.Max(0,snackCount), bagCount=Mathf.Max(0,bagCount), shopAffinity=NormalizeAffinity(shopAffinity), debt=Mathf.Clamp(debt,0,1000000), revision = ++instance.revision };
        PlayerPrefs.SetString(DataKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        if (!string.IsNullOrWhiteSpace(WorkerUrl)) instance.StartCoroutine(instance.Upload(data));
    }

    static int[] NormalizeAffinity(int[] source){
        int[] result=new int[10];
        if(source!=null)for(int i=0;i<Mathf.Min(source.Length,10);i++)result[i]=Mathf.Clamp(source[i],0,100);
        return result;
    }

    public static void SyncFromCloud(Action<SaveData> onLoaded)
    {
        if (instance == null) Boot();
        var local = LoadLocal(); instance.revision = local.revision;
        if (!string.IsNullOrWhiteSpace(WorkerUrl)) instance.StartCoroutine(instance.Download(onLoaded));
        else onLoaded?.Invoke(LoadLocal());
    }

    IEnumerator Upload(SaveData data)
    {
        string url = WorkerUrl + "?id=" + UnityWebRequest.EscapeURL(playerId);
        using (var req = new UnityWebRequest(url, "PUT"))
        {
            req.timeout = 10;
            byte[] body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) Debug.LogWarning("Diva cloud save upload failed: " + req.error);
        }
    }

    IEnumerator Download(Action<SaveData> onLoaded)
    {
        string url = WorkerUrl + "?id=" + UnityWebRequest.EscapeURL(playerId);
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            SaveData local=LoadLocal();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var cloud = JsonUtility.FromJson<SaveData>(req.downloadHandler.text);
                    if(cloud!=null){cloud.shopAffinity=NormalizeAffinity(cloud.shopAffinity);cloud.debt=Mathf.Clamp(cloud.debt,0,1000000);}
                    if (cloud != null && cloud.found && cloud.revision >= local.revision)
                    {
                        revision=cloud.revision;
                        PlayerPrefs.SetString(DataKey,JsonUtility.ToJson(cloud));
                        PlayerPrefs.Save();
                        onLoaded?.Invoke(cloud);
                        yield break;
                    }
                    // The device has a newer local revision or the cloud record is empty.
                    // Push it now, instead of waiting for another gameplay purchase/reward.
                    int cloudRevision=cloud!=null?Mathf.Max(0,cloud.revision):0;
                    if(local.found && local.revision>cloudRevision)StartCoroutine(Upload(local));
                }
                catch (Exception e) { Debug.LogWarning("Diva cloud save parse failed: " + e.Message); }
            }
            else Debug.LogWarning("Diva cloud save download failed: " + req.error);
            onLoaded?.Invoke(local);
        }
    }
}

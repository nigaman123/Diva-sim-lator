using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class NeighborhoodGameManager : MonoBehaviour
{
    public static NeighborhoodGameManager Instance { get; private set; }

    const string MoneyKey = "Neighborhood_Money";
    const string FameKey = "Neighborhood_Fame";
    const string CompletedKey = "Neighborhood_Completed";
    const string ActiveQuestKey = "Neighborhood_ActiveQuest";
    const string PickupDoneKey = "Neighborhood_PickupDone";

    public int Money { get; private set; }
    public int Fame { get; private set; }
    public string ActiveQuestId { get; private set; }
    public bool ActiveItemCollected { get; private set; }

    readonly HashSet<string> completed = new HashSet<string>();
    QuestNpc nearbyNpc;
    Text moneyText, fameText, questText, dialogueText;
    Button talkButton;
    GameObject dialoguePanel;
    Font uiFont;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Money = PlayerPrefs.GetInt(MoneyKey, 50);
        Fame = PlayerPrefs.GetInt(FameKey, 0);
        ActiveQuestId = PlayerPrefs.GetString(ActiveQuestKey, "");
        ActiveItemCollected = PlayerPrefs.GetInt(PickupDoneKey, 0) == 1;
        string saved = PlayerPrefs.GetString(CompletedKey, "");
        foreach (string id in saved.Split('|')) if (!string.IsNullOrEmpty(id)) completed.Add(id);
    }

    void Start()
    {
        BuildInterface();
        RefreshUI();
        SetDialogue("Mahalleye hoş geldin! Esnaftan görev alabilirsin.");
    }

    public void SetNearbyNpc(QuestNpc npc)
    {
        nearbyNpc = npc;
        if (talkButton != null) talkButton.gameObject.SetActive(npc != null);
    }

    public void Interact()
    {
        if (nearbyNpc == null) return;
        QuestNpc npc = nearbyNpc;

        if (!string.IsNullOrEmpty(ActiveQuestId))
        {
            if (ActiveQuestId != npc.QuestId)
            {
                SetDialogue("Önce aldığın görevi tamamla. Aynı anda yalnızca bir görev alabilirsin.");
                return;
            }

            if (!ActiveItemCollected)
            {
                SetDialogue(npc.NpcName + ": " + npc.WaitingLine);
                return;
            }

            // Clear the active quest before granting rewards to prevent double claims.
            string claimedId = ActiveQuestId;
            ActiveQuestId = "";
            ActiveItemCollected = false;
            completed.Add(claimedId);
            Money += npc.MoneyReward;
            Fame += npc.FameReward;
            SaveAll();
            RefreshUI();
            SetDialogue(npc.NpcName + ": Helal, işi hallettin! +" + npc.MoneyReward + " TL, +" + npc.FameReward + " Nam.");
            return;
        }

        if (completed.Contains(npc.QuestId))
        {
            SetDialogue(npc.NpcName + ": Bu işi zaten tamamladın. Sağ ol!");
            return;
        }

        ActiveQuestId = npc.QuestId;
        ActiveItemCollected = false;
        SaveAll();
        RefreshUI();
        SetDialogue(npc.NpcName + ": " + npc.QuestDescription);
    }

    public bool CanCollect(string questId)
    {
        return !string.IsNullOrEmpty(questId) &&
               ActiveQuestId == questId &&
               !ActiveItemCollected &&
               !completed.Contains(questId);
    }

    public void CollectItem(string questId)
    {
        if (!CanCollect(questId)) return;
        ActiveItemCollected = true;
        SaveAll();
        RefreshUI();
        SetDialogue("Görev eşyasını aldın. Esnafa geri dön ve teslim et.");
    }

    void SaveAll()
    {
        PlayerPrefs.SetInt(MoneyKey, Money);
        PlayerPrefs.SetInt(FameKey, Fame);
        PlayerPrefs.SetString(ActiveQuestKey, ActiveQuestId);
        PlayerPrefs.SetInt(PickupDoneKey, ActiveItemCollected ? 1 : 0);
        PlayerPrefs.SetString(CompletedKey, string.Join("|", completed));
        PlayerPrefs.Save();
    }

    void RefreshUI()
    {
        if (moneyText != null) moneyText.text = Money + " TL";
        if (fameText != null) fameText.text = "NAM  " + Fame;
        if (questText != null)
        {
            if (string.IsNullOrEmpty(ActiveQuestId)) questText.text = "AKTİF GÖREV  •  Yok";
            else questText.text = ActiveItemCollected ? "GÖREV  •  Eşyayı esnafa teslim et" : "GÖREV  •  " + ActiveQuestId + " — eşyayı bul";
        }
    }

    void SetDialogue(string message)
    {
        if (dialogueText != null) dialogueText.text = message;
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
    }

    void BuildInterface()
    {
        uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        GameObject canvasObject = new GameObject("Neighborhood HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        moneyText = MakeText(canvasObject.transform, "Money", "50 TL", new Vector2(0.02f, 0.94f), new Vector2(0.22f, 0.99f), 34, TextAnchor.MiddleLeft);
        fameText = MakeText(canvasObject.transform, "Fame", "NAM  0", new Vector2(0.78f, 0.94f), new Vector2(0.98f, 0.99f), 34, TextAnchor.MiddleRight);
        questText = MakeText(canvasObject.transform, "Quest", "AKTİF GÖREV  •  Yok", new Vector2(0.22f, 0.88f), new Vector2(0.78f, 0.95f), 27, TextAnchor.MiddleCenter);
        dialoguePanel = MakePanel(canvasObject.transform, "DialoguePanel", new Vector2(0.16f, 0.025f), new Vector2(0.84f, 0.17f), new Color(0.035f, 0.045f, 0.06f, 0.86f));
        dialogueText = MakeText(dialoguePanel.transform, "Dialogue", "Mahalleye hoş geldin!", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), 25, TextAnchor.MiddleLeft);
        GameObject button = MakePanel(canvasObject.transform, "TalkButton", new Vector2(0.77f, 0.20f), new Vector2(0.96f, 0.31f), new Color(0.12f, 0.42f, 0.24f, 0.96f));
        talkButton = button.AddComponent<Button>();
        talkButton.targetGraphic = button.GetComponent<Image>();
        talkButton.onClick.AddListener(Interact);
        MakeText(button.transform, "TalkLabel", "KONUŞ", Vector2.zero, Vector2.one, 30, TextAnchor.MiddleCenter);
        button.SetActive(false);
    }

    GameObject MakePanel(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    Text MakeText(Transform parent, string objectName, string value, Vector2 anchorMin, Vector2 anchorMax, int size, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(8, 4); rect.offsetMax = new Vector2(-8, -4);
        Text label = textObject.GetComponent<Text>();
        label.font = uiFont; label.text = value; label.fontSize = size;
        label.alignment = alignment; label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }
}

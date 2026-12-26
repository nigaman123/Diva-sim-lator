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
    Sprite panelSprite, buttonSprite, coinSprite, fameSprite;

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
        LoadUiPackSprites();
        BuildInterface();
        RefreshUI();
        SetDialogue("Mahalleye hoş geldin! Esnaftan görev alabilirsin.");
    }

    void LoadUiPackSprites()
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("KenneyUI");
        panelSprite = FindSprite(sprites, "panel", "window", "box", "frame");
        buttonSprite = FindSprite(sprites, "round", "circle", "button-round", "button_circle");
        coinSprite = FindSprite(sprites, "coin", "money");
        fameSprite = FindSprite(sprites, "star", "medal", "badge");
        if (buttonSprite == null) buttonSprite = FindSprite(sprites, "button");
        Debug.Log("Kenney UI sprites loaded: " + sprites.Length);
    }

    Sprite FindSprite(Sprite[] sprites, params string[] terms)
    {
        foreach (string term in terms)
            foreach (Sprite sprite in sprites)
                if (sprite.name.ToLowerInvariant().Contains(term)) return sprite;
        return null;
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
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            var playerGame = playerObject.GetComponent<BickinOyun>();
            if (playerGame != null) playerGame.Konus();
        }
        var npcAnimation = npc.GetComponentInChildren<Animation>(true);
        if (npcAnimation != null && npcAnimation["talk"] != null) npcAnimation.CrossFade("talk", 0.1f);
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
        return !string.IsNullOrEmpty(questId) && ActiveQuestId == questId &&
               !ActiveItemCollected && !completed.Contains(questId);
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

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        moneyText = MakeText(canvasObject.transform, "Money", "50 TL", new Vector2(0.02f, 0.93f), new Vector2(0.22f, 0.99f), 34, TextAnchor.MiddleLeft, coinSprite);
        fameText = MakeText(canvasObject.transform, "Fame", "NAM  0", new Vector2(0.78f, 0.93f), new Vector2(0.98f, 0.99f), 34, TextAnchor.MiddleRight, fameSprite);
        questText = MakeText(canvasObject.transform, "Quest", "AKTİF GÖREV  •  Yok", new Vector2(0.22f, 0.87f), new Vector2(0.78f, 0.94f), 27, TextAnchor.MiddleCenter, null);

        dialoguePanel = MakePanel(canvasObject.transform, "DialoguePanel", new Vector2(0.12f, 0.025f), new Vector2(0.88f, 0.17f), new Color(0.035f, 0.045f, 0.06f, 0.92f), panelSprite);
        dialogueText = MakeText(dialoguePanel.transform, "Dialogue", "Mahalleye hoş geldin!", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), 25, TextAnchor.MiddleLeft, null);

        GameObject button = MakePanel(canvasObject.transform, "TalkButton", new Vector2(0.82f, 0.20f), new Vector2(0.96f, 0.34f), new Color(0.13f, 0.48f, 0.27f, 1f), buttonSprite);
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.82f, 0.18f);
        buttonRect.anchorMax = new Vector2(0.96f, 0.32f);
        buttonRect.offsetMin = Vector2.zero; buttonRect.offsetMax = Vector2.zero;
        talkButton = button.AddComponent<Button>();
        talkButton.targetGraphic = button.GetComponent<Image>();
        talkButton.onClick.AddListener(Interact);
        MakeText(button.transform, "TalkLabel", "KONUŞ", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), 25, TextAnchor.MiddleCenter, null);
        button.SetActive(false);
    }

    GameObject MakePanel(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Color color, Sprite sprite)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        if (sprite != null) { image.sprite = sprite; image.type = Image.Type.Sliced; }
        return panel;
    }

    Text MakeText(Transform parent, string objectName, string value, Vector2 anchorMin, Vector2 anchorMax, int size, TextAnchor alignment, Sprite icon)
    {
        if (icon != null)
        {
            GameObject iconObject = new GameObject(objectName + "Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(parent, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(anchorMin.x, 0.15f);
            iconRect.anchorMax = new Vector2(anchorMin.x, 0.85f);
            iconRect.sizeDelta = new Vector2(42, 0);
            iconRect.anchoredPosition = new Vector2(22, 0);
            iconObject.GetComponent<Image>().sprite = icon;
            iconObject.GetComponent<Image>().preserveAspect = true;
            anchorMin.x += 0.045f;
        }
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(8, 4); rect.offsetMax = new Vector2(-8, -4);
        Text label = textObject.GetComponent<Text>();
        label.font = uiFont; label.text = value; label.fontSize = size;
        label.alignment = alignment; label.color = Color.white;
        label.fontStyle = FontStyle.Bold;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }
}

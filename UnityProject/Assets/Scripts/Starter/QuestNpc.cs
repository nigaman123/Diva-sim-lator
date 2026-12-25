using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class QuestNpc : MonoBehaviour
{
    [SerializeField] private string questId = "grocer_delivery";
    [SerializeField] private string npcName = "Bakkal";
    [TextArea] [SerializeField] private string questDescription = "Bakkalın paketini alıp geri getir.";
    [SerializeField] private string waitingLine = "Paket henüz gelmedi, alıp gel.";
    [SerializeField] private int moneyReward = 150;
    [SerializeField] private int fameReward = 10;

    public string QuestId => questId;
    public string NpcName => npcName;
    public string QuestDescription => questDescription;
    public string WaitingLine => waitingLine;
    public int MoneyReward => moneyReward;
    public int FameReward => fameReward;

    public void Configure(string id, string name, string description, string wait, int money, int fame)
    {
        questId = id;
        npcName = name;
        questDescription = description;
        waitingLine = wait;
        moneyReward = money;
        fameReward = fame;
    }

    private void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2.5f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && NeighborhoodGameManager.Instance != null)
            NeighborhoodGameManager.Instance.SetNearbyNpc(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && NeighborhoodGameManager.Instance != null)
            NeighborhoodGameManager.Instance.SetNearbyNpc(null);
    }
}

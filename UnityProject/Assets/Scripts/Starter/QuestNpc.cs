using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class QuestNpc : MonoBehaviour
{
    [SerializeField] string questId = "grocer_delivery";
    [SerializeField] string npcName = "Bakkal";
    [TextArea] [SerializeField] string questDescription = "Bakkalın paketini alıp geri getir.";
    [SerializeField] string waitingLine = "Paket henüz gelmedi, alıp gel.";
    [SerializeField] int moneyReward = 150;
    [SerializeField] int fameReward = 10;

    public string QuestId => questId;
    public string NpcName => npcName;
    public string QuestDescription => questDescription;
    public string WaitingLine => waitingLine;
    public int MoneyReward => moneyReward;
    public int FameReward => fameReward;

    void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2.5f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && NeighborhoodGameManager.Instance != null)
            NeighborhoodGameManager.Instance.SetNearbyNpc(this);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && NeighborhoodGameManager.Instance != null)
            NeighborhoodGameManager.Instance.SetNearbyNpc(null);
    }
}

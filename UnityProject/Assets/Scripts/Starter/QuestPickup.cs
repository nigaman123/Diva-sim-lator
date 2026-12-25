using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class QuestPickup : MonoBehaviour
{
    [SerializeField] string questId = "grocer_delivery";

    public void Configure(string id) => questId = id;

    void Awake()
    {
        Collider itemCollider = GetComponent<Collider>();
        itemCollider.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (NeighborhoodGameManager.Instance == null) return;
        if (!NeighborhoodGameManager.Instance.CanCollect(questId)) return;

        NeighborhoodGameManager.Instance.CollectItem(questId);
        gameObject.SetActive(false);
    }
}

using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class UltimatePickup : MonoBehaviour
{
    private const string ActiveWingName = "__WingUltimateEffect";

    [SerializeField] private GameObject wingPrefab;
    [SerializeField] private float wingDuration = 5f;
    [SerializeField] private Vector2 wingLocalOffset = Vector2.zero;
    [SerializeField] private bool refreshExistingWing = true;

    private Collider2D pickupCollider;
    private bool collected;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider2D>();
        pickupCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider2D other)
    {
        if (collected)
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        collected = true;
        SpawnWing(player.transform);
        Destroy(gameObject);
    }

    private void SpawnWing(Transform playerTransform)
    {
        if (wingPrefab == null)
        {
            return;
        }

        if (refreshExistingWing)
        {
            Transform existingWing = playerTransform.Find(ActiveWingName);
            if (existingWing != null)
            {
                Destroy(existingWing.gameObject);
            }
        }

        GameObject wing = Instantiate(wingPrefab, playerTransform);
        wing.name = ActiveWingName;
        wing.transform.localPosition = wingLocalOffset;
        wing.transform.localRotation = Quaternion.identity;
        Destroy(wing, wingDuration);
    }
}

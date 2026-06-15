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
    [SerializeField] private BulletController ultimateBulletPrefab;
    [SerializeField] private float ultimateFireInterval = 0.12f;
    [SerializeField] private int ultimateBulletsPerWave = 8;
    [SerializeField] private float ultimateAngularSpeed = 360f;
    [SerializeField] private float ultimateBulletSpawnRadius;
    [SerializeField] private int ultimateBulletDamage = 1;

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
        SpawnWing(player);
        Destroy(gameObject);
    }

    private void SpawnWing(PlayerController player)
    {
        if (wingPrefab == null)
        {
            return;
        }

        Transform playerTransform = player.transform;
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
        StartBulletEmitter(wing, player);
        Destroy(wing, wingDuration);
    }

    private void StartBulletEmitter(GameObject host, PlayerController player)
    {
        if (ultimateBulletPrefab == null)
        {
            return;
        }

        UltimateBulletEmitter emitter = host.AddComponent<UltimateBulletEmitter>();
        emitter.Initialize(
            player.transform,
            ultimateBulletPrefab,
            player.GetComponent<Collider2D>(),
            wingDuration,
            ultimateFireInterval,
            ultimateBulletsPerWave,
            ultimateAngularSpeed,
            ultimateBulletSpawnRadius,
            ultimateBulletDamage);
    }
}

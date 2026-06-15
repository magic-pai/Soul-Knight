using UnityEngine;

[DisallowMultipleComponent]
public sealed class UltimateBulletEmitter : MonoBehaviour
{
    private Transform fireOrigin;
    private BulletController bulletPrefab;
    private Collider2D ownerCollider;
    private float duration;
    private float fireInterval;
    private int bulletsPerWave;
    private float angularSpeedRadians;
    private float spawnRadius;
    private int bulletDamage;
    private float elapsed;
    private float fireTimer;

    public void Initialize(
        Transform origin,
        BulletController prefab,
        Collider2D owner,
        float effectDuration,
        float interval,
        int waveBulletCount,
        float angularSpeedDegrees,
        float radius,
        int damage)
    {
        fireOrigin = origin;
        bulletPrefab = prefab;
        ownerCollider = owner;
        duration = Mathf.Max(0.01f, effectDuration);
        fireInterval = Mathf.Max(0.02f, interval);
        bulletsPerWave = Mathf.Max(1, waveBulletCount);
        angularSpeedRadians = angularSpeedDegrees * Mathf.Deg2Rad;
        spawnRadius = Mathf.Max(0f, radius);
        bulletDamage = Mathf.Max(1, damage);
        elapsed = 0f;
        fireTimer = 0f;

        FireWave();
    }

    private void Update()
    {
        if (fireOrigin == null || bulletPrefab == null)
        {
            Destroy(this);
            return;
        }

        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(this);
            return;
        }

        fireTimer += Time.deltaTime;
        while (fireTimer >= fireInterval)
        {
            fireTimer -= fireInterval;
            FireWave();
        }
    }

    private void FireWave()
    {
        Vector2 originPosition = fireOrigin.position;
        float baseAngle = elapsed * angularSpeedRadians;
        float angleStep = Mathf.PI * 2f / bulletsPerWave;

        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = baseAngle + angleStep * i;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 spawnPosition = originPosition + direction * spawnRadius;

            BulletController bullet = Instantiate(bulletPrefab, spawnPosition, Quaternion.identity);
            bullet.Initialize(direction, bulletDamage, ownerCollider);
        }
    }
}

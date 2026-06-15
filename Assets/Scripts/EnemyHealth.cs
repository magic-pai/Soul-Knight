using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HitFlashEffect))]
public sealed class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float destroyDelay = 0.05f;
    [SerializeField] private Vector2 damageNumberOffset = new(0f, 0.45f);
    [SerializeField] private DamageNumber damageNumberPrefab;

    private HitFlashEffect hitFlash;
    private SpriteRenderer spriteRenderer;
    private int currentHealth;
    private bool dead;

    private void Awake()
    {
        hitFlash = GetComponent<HitFlashEffect>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentHealth = Mathf.Max(1, maxHealth);
    }

    public void TakeDamage(int damage, Vector2 hitPosition)
    {
        if (dead || damage <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        hitFlash.Flash();
        DamageNumber.Spawn(damageNumberPrefab, hitPosition + damageNumberOffset, damage, spriteRenderer);

        if (currentHealth <= 0)
        {
            dead = true;
            Destroy(gameObject, destroyDelay);
        }
    }
}

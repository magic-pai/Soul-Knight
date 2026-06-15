using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float contactDamageInterval = 2f;
    [SerializeField] private DamageNumber damageNumberPrefab;
    [SerializeField] private Vector2 damageNumberOffset = new(0f, 0.45f);

    private Animator animator;
    private PlayerHitFlash hitFlash;
    private SpriteRenderer spriteRenderer;
    private float nextContactDamageTime;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        hitFlash = GetComponent<PlayerHitFlash>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (hitFlash == null)
        {
            hitFlash = gameObject.AddComponent<PlayerHitFlash>();
        }

        CurrentHealth = Mathf.Max(1, maxHealth);
    }

    public bool TryTakeContactDamage(int damage)
    {
        if (Time.time < nextContactDamageTime || IsDead)
        {
            return false;
        }

        nextContactDamageTime = Time.time + contactDamageInterval;
        TakeDamage(damage);
        return true;
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || IsDead)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        hitFlash.Flash();
        DamageNumber.Spawn(damageNumberPrefab, (Vector2)transform.position + damageNumberOffset, damage, spriteRenderer);

        if (CurrentHealth == 0 && animator != null)
        {
            animator.SetTrigger("Die");
        }

        Debug.Log($"Player HP: {CurrentHealth}/{maxHealth}");
    }
}

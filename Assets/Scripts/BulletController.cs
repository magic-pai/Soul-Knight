using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public sealed class BulletController : MonoBehaviour
{
    [SerializeField] private float speed = 8f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private int damage = 1;

    private Rigidbody2D rigidBody;
    private CircleCollider2D circleCollider;
    private Collider2D ownerCollider;
    private Vector2 direction = Vector2.right;
    private bool initialized;

    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        circleCollider = GetComponent<CircleCollider2D>();
        ConfigurePhysics();
    }

    private void Start()
    {
        if (!initialized)
        {
            Initialize(transform.right, damage, null);
        }
    }

    private void FixedUpdate()
    {
        rigidBody.MovePosition(rigidBody.position + direction * (speed * Time.fixedDeltaTime));
    }

    public void Initialize(Vector2 shootDirection, int bulletDamage, Collider2D owner)
    {
        direction = shootDirection.sqrMagnitude > 0.001f ? shootDirection.normalized : Vector2.right;
        damage = Mathf.Max(1, bulletDamage);
        ownerCollider = owner;
        initialized = true;

        if (ownerCollider != null)
        {
            Physics2D.IgnoreCollision(circleCollider, ownerCollider, true);
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == ownerCollider
            || other.GetComponentInParent<PlayerHealth>() != null
            || other.GetComponentInParent<BulletController>() != null)
        {
            return;
        }

        EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damage, transform.position);
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger || other.GetComponent<TilemapCollider2D>() != null || other.GetComponent<EdgeCollider2D>() != null)
        {
            Destroy(gameObject);
        }
    }

    private void ConfigurePhysics()
    {
        rigidBody.gravityScale = 0f;
        rigidBody.freezeRotation = true;
        rigidBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        rigidBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        circleCollider.isTrigger = true;
    }
}

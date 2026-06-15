using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerHitFlash))]
public sealed class PlayerController : MonoBehaviour
{
    private const string DirectionParameter = "Direction";
    private const string AttackParameter = "Attack";

    private const int DirectionDown = 0;
    private const int DirectionLeft = 1;
    private const int DirectionRight = 2;
    private const int DirectionUp = 3;

    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float colliderRadius = 0.45f;
    [SerializeField] private Vector2 colliderOffset = Vector2.zero;
    [SerializeField] private BulletController bulletPrefab;
    [SerializeField] private float fireInterval = 0.5f;
    [SerializeField] private float bulletSpawnDistance = 0.65f;
    [SerializeField] private Vector2 horizontalBulletSpawnOffset = new(0f, -0.12f);
    [SerializeField] private Vector2 verticalBulletSpawnOffset = Vector2.zero;
    [SerializeField] private int bulletDamage = 1;

    private Animator animator;
    private Rigidbody2D rigidBody;
    private CircleCollider2D circleCollider;
    private Vector2 moveInput;
    private int direction = DirectionDown;
    private float nextFireTime;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rigidBody = GetComponent<Rigidbody2D>();
        if (rigidBody == null)
        {
            rigidBody = gameObject.AddComponent<Rigidbody2D>();
        }

        circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider == null)
        {
            circleCollider = gameObject.AddComponent<CircleCollider2D>();
        }

        ConfigurePhysics();
    }

    private void Update()
    {
        moveInput = ReadMoveInput();
        UpdateFacingDirection();
        animator.SetInteger(DirectionParameter, direction);
        bool attackPressed = WasAttackPressed();
        bool attackHeld = IsAttackHeld();

        if (attackPressed || (attackHeld && Time.time >= nextFireTime))
        {
            animator.SetTrigger(AttackParameter);
            FireBullet();
            nextFireTime = Time.time + fireInterval;
        }
    }

    private void FixedUpdate()
    {
        Move();
    }

    private Vector2 ReadMoveInput()
    {
        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                input.x -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                input.x += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                input.y -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                input.y += 1f;
            }
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 gamepadInput = gamepad.leftStick.ReadValue();
            if (gamepadInput.sqrMagnitude < 0.01f)
            {
                gamepadInput = gamepad.dpad.ReadValue();
            }

            if (gamepadInput.sqrMagnitude > input.sqrMagnitude)
            {
                input = gamepadInput;
            }
        }

        return Vector2.ClampMagnitude(input, 1f);
    }

    private void UpdateFacingDirection()
    {
        if (moveInput.sqrMagnitude < 0.01f)
        {
            return;
        }

        if (Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y))
        {
            direction = moveInput.x > 0f ? DirectionRight : DirectionLeft;
            return;
        }

        direction = moveInput.y > 0f ? DirectionUp : DirectionDown;
    }

    private void Move()
    {
        Vector2 movement = moveInput * (moveSpeed * Time.fixedDeltaTime);
        rigidBody.MovePosition(rigidBody.position + movement);
    }

    private void ConfigurePhysics()
    {
        rigidBody.gravityScale = 0f;
        rigidBody.freezeRotation = true;
        rigidBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        rigidBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        circleCollider.isTrigger = false;
        circleCollider.radius = colliderRadius;
        circleCollider.offset = colliderOffset;
    }

    private void FireBullet()
    {
        if (bulletPrefab == null)
        {
            return;
        }

        Vector2 shootDirection = GetFacingDirection();
        Vector2 spawnPosition = rigidBody.position + shootDirection * bulletSpawnDistance + GetBulletSpawnOffset();
        BulletController bullet = Instantiate(bulletPrefab, spawnPosition, Quaternion.identity);
        bullet.Initialize(shootDirection, bulletDamage, circleCollider);
    }

    private Vector2 GetBulletSpawnOffset()
    {
        if (direction == DirectionLeft || direction == DirectionRight)
        {
            return horizontalBulletSpawnOffset;
        }

        return verticalBulletSpawnOffset;
    }

    private Vector2 GetFacingDirection()
    {
        return direction switch
        {
            DirectionLeft => Vector2.left,
            DirectionRight => Vector2.right,
            DirectionUp => Vector2.up,
            _ => Vector2.down
        };
    }

    private static bool WasAttackPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad gamepad = Gamepad.current;

        return (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame);
    }

    private static bool IsAttackHeld()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad gamepad = Gamepad.current;

        return (keyboard != null && (keyboard.enterKey.isPressed || keyboard.jKey.isPressed))
            || (mouse != null && mouse.leftButton.isPressed)
            || (gamepad != null && gamepad.buttonWest.isPressed);
    }
}

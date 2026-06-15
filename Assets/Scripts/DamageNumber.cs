using UnityEngine;

[DisallowMultipleComponent]
public sealed class DamageNumber : MonoBehaviour
{
    [SerializeField] private Color textColor = new(1f, 0.08f, 0.04f, 1f);
    [SerializeField] private float lifetime = 0.65f;
    [SerializeField] private float fadeStartRatio = 0.45f;
    [SerializeField] private float gravity = -10.5f;
    [SerializeField] private Vector2 horizontalVelocityRange = new(-1.2f, 1.2f);
    [SerializeField] private Vector2 upwardVelocityRange = new(2.8f, 3.8f);
    [SerializeField] private float horizontalDamping = 0.35f;
    [SerializeField] private float characterSize = 0.28f;
    [SerializeField] private int fontSize = 48;
    [SerializeField] private int sortingOrderOffset = 20;

    private TextMesh textMesh;
    private MeshRenderer meshRenderer;
    private Vector2 velocity;
    private float age;

    public static DamageNumber Spawn(DamageNumber prefab, Vector2 position, int damage, SpriteRenderer sortingSource = null)
    {
        DamageNumber number = prefab != null
            ? Instantiate(prefab)
            : CreateRuntimeInstance();

        number.Show(position, damage, sortingSource);
        return number;
    }

    public static DamageNumber Spawn(Vector2 position, int damage, SpriteRenderer sortingSource = null)
    {
        DamageNumber number = CreateRuntimeInstance();
        number.Show(position, damage, sortingSource);
        return number;
    }

    private static DamageNumber CreateRuntimeInstance()
    {
        GameObject instance = new("DamageNumber");
        return instance.AddComponent<DamageNumber>();
    }

    private void Awake()
    {
        EnsureComponents();
    }

    private void Show(Vector2 position, int damage, SpriteRenderer sortingSource)
    {
        EnsureComponents();

        transform.position = position;
        transform.rotation = Quaternion.identity;

        textMesh.text = damage.ToString();
        textMesh.color = textColor;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.characterSize = characterSize;
        textMesh.fontSize = fontSize;

        if (sortingSource != null)
        {
            meshRenderer.sortingLayerID = sortingSource.sortingLayerID;
            meshRenderer.sortingOrder = sortingSource.sortingOrder + sortingOrderOffset;
        }
        else
        {
            meshRenderer.sortingOrder = sortingOrderOffset;
        }

        age = 0f;
        velocity = new Vector2(
            Random.Range(horizontalVelocityRange.x, horizontalVelocityRange.y),
            Random.Range(upwardVelocityRange.x, upwardVelocityRange.y));
    }

    private void Update()
    {
        age += Time.deltaTime;
        velocity.y += gravity * Time.deltaTime;
        velocity.x = Mathf.MoveTowards(velocity.x, 0f, horizontalDamping * Time.deltaTime);
        transform.position += (Vector3)(velocity * Time.deltaTime);

        float fadeStart = lifetime * Mathf.Clamp01(fadeStartRatio);
        float fadeProgress = Mathf.InverseLerp(fadeStart, lifetime, age);
        Color color = textMesh.color;
        color.a = textColor.a * (1f - fadeProgress);
        textMesh.color = color;

        if (age >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void EnsureComponents()
    {
        textMesh = GetComponent<TextMesh>();
        if (textMesh == null)
        {
            textMesh = gameObject.AddComponent<TextMesh>();
        }

        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }

        if (textMesh.font == null)
        {
            textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        if (meshRenderer.sharedMaterial == null && textMesh.font != null)
        {
            meshRenderer.sharedMaterial = textMesh.font.material;
        }
    }
}

using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class PlayerHitFlash : MonoBehaviour
{
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private int sortingOrderOffset = 1;

    private const string SilhouetteName = "__HitFlashSilhouette";
    private const string SolidColorShaderName = "Custom/SpriteSolidColor";

    private SpriteRenderer sourceRenderer;
    private SpriteRenderer silhouetteRenderer;
    private Coroutine flashRoutine;
    private bool isFlashing;

    private void Awake()
    {
        sourceRenderer = GetComponent<SpriteRenderer>();
        EnsureSilhouetteRenderer();
        HideSilhouette();
    }

    private void LateUpdate()
    {
        if (isFlashing)
        {
            SyncSilhouetteRenderer();
        }
    }

    public void Flash()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        EnsureSilhouetteRenderer();

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        isFlashing = true;
        SyncSilhouetteRenderer();
        silhouetteRenderer.enabled = true;

        yield return new WaitForSeconds(flashDuration);

        HideSilhouette();
    }

    private void EnsureSilhouetteRenderer()
    {
        if (silhouetteRenderer != null)
        {
            return;
        }

        Transform existing = transform.Find(SilhouetteName);
        GameObject silhouette = existing != null ? existing.gameObject : new GameObject(SilhouetteName);
        silhouette.transform.SetParent(transform, false);
        silhouette.transform.localPosition = Vector3.zero;
        silhouette.transform.localRotation = Quaternion.identity;
        silhouette.transform.localScale = Vector3.one;

        silhouetteRenderer = silhouette.GetComponent<SpriteRenderer>();
        if (silhouetteRenderer == null)
        {
            silhouetteRenderer = silhouette.AddComponent<SpriteRenderer>();
        }

        Shader solidColorShader = Shader.Find(SolidColorShaderName);
        if (solidColorShader != null)
        {
            silhouetteRenderer.material = new Material(solidColorShader);
        }
    }

    private void SyncSilhouetteRenderer()
    {
        silhouetteRenderer.sprite = sourceRenderer.sprite;
        silhouetteRenderer.flipX = sourceRenderer.flipX;
        silhouetteRenderer.flipY = sourceRenderer.flipY;
        silhouetteRenderer.drawMode = sourceRenderer.drawMode;
        silhouetteRenderer.size = sourceRenderer.size;
        silhouetteRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        silhouetteRenderer.sortingOrder = sourceRenderer.sortingOrder + sortingOrderOffset;
        silhouetteRenderer.color = flashColor;
    }

    private void HideSilhouette()
    {
        isFlashing = false;
        flashRoutine = null;

        if (silhouetteRenderer != null)
        {
            silhouetteRenderer.enabled = false;
        }
    }
}

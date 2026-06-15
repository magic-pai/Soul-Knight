using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new(0f, 0f, -10f);
    [SerializeField, Min(0f)] private float smoothTime = 0.12f;
    [SerializeField] private bool snapOnStart = true;

    private Vector3 followVelocity;

    private void Start()
    {
        ResolveTarget();

        if (snapOnStart && target != null)
        {
            transform.position = GetTargetPosition();
        }
    }

    private void LateUpdate()
    {
        if (target == null && !ResolveTarget())
        {
            return;
        }

        Vector3 targetPosition = GetTargetPosition();
        transform.position = smoothTime <= 0f
            ? targetPosition
            : Vector3.SmoothDamp(transform.position, targetPosition, ref followVelocity, smoothTime);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        followVelocity = Vector3.zero;
    }

    private bool ResolveTarget()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            return false;
        }

        target = player.transform;
        return true;
    }

    private Vector3 GetTargetPosition()
    {
        return target.position + offset;
    }
}

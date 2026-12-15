using UnityEngine;

public sealed class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float upperDeadZone = 2.5f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.15f;

    private float verticalVelocity;

    private void Awake()
    {
        if (target == null)
        {
            Debug.LogError("CameraFollow2D requires a target.", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        Follow(Time.deltaTime);
    }

    internal void SetTarget(Transform followTarget)
    {
        target = followTarget;
    }

    internal void Follow(float deltaTime)
    {
        if (target == null)
            return;

        Vector3 position = transform.position;
        float deadZoneTop = position.y + upperDeadZone;
        if (target.position.y <= deadZoneTop)
        {
            verticalVelocity = 0f;
            return;
        }

        float targetY = target.position.y - upperDeadZone;
        float nextY = Mathf.SmoothDamp(
            position.y,
            targetY,
            ref verticalVelocity,
            smoothTime,
            Mathf.Infinity,
            deltaTime);
        transform.position = new Vector3(position.x, Mathf.Max(position.y, nextY), position.z);
    }
}

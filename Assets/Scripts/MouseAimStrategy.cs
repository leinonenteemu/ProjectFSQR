using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MouseAimStrategy : AimInputStrategy
{
    private readonly Camera _aimCamera;

    private Vector2 _pointerPosition;
    private bool _hasPointerPosition;

    public MouseAimStrategy(InputAction aimAction, Camera aimCamera) : base(aimAction, 1)
    {
        _aimCamera = aimCamera;
    }

    protected override void HandleAimValue(Vector2 value, InputDevice inputDevice, bool notify)
    {
        _pointerPosition = value;
        _hasPointerPosition = true;
        IsAvailable = inputDevice.added && _aimCamera != null;
        if (notify)
            NotifyActive();
    }

    public override bool TryGetAimDirection(Vector2 origin, out Vector2 direction)
    {
        direction = Vector2.zero;
        if (!IsAvailable || !_hasPointerPosition || _aimCamera == null)
            return false;

        float cameraDistance = Mathf.Abs(_aimCamera.transform.position.z);
        Vector3 worldPosition = _aimCamera.ScreenToWorldPoint(
            new Vector3(_pointerPosition.x, _pointerPosition.y, cameraDistance));
        Vector2 pointerDirection = (Vector2)worldPosition - origin;
        if (pointerDirection.sqrMagnitude <= 0.0001f)
            return false;

        direction = pointerDirection.normalized;
        return true;
    }
}

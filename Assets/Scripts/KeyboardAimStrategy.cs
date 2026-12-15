using UnityEngine;
using UnityEngine.InputSystem;

public sealed class KeyboardAimStrategy : AimInputStrategy
{
    private Vector2 _aimDirection;
    private bool _hasAimDirection;

    public KeyboardAimStrategy(InputAction aimAction) : base(aimAction, 3)
    {
    }

    protected override void HandleAimValue(Vector2 value, InputDevice inputDevice, bool notify)
    {
        if (value.sqrMagnitude <= 0.0001f)
            return;

        _aimDirection = value.normalized;
        _hasAimDirection = true;
        IsAvailable = inputDevice.added;
        if (notify)
            NotifyActive();
    }

    public override bool TryGetAimDirection(Vector2 origin, out Vector2 direction)
    {
        direction = _aimDirection;
        return IsAvailable && _hasAimDirection;
    }
}

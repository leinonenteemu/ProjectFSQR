using UnityEngine;
using UnityEngine.InputSystem;

public sealed class GamepadAimStrategy : AimInputStrategy
{
    private const float MinimumAimMagnitudeSquared = 0.04f;

    private Vector2 _aimDirection;
    private bool _hasAimDirection;

    public GamepadAimStrategy(InputAction aimAction) : base(aimAction, 2)
    {
    }

    protected override void HandleAimValue(Vector2 value, InputDevice inputDevice, bool notify)
    {
        if (value.sqrMagnitude <= MinimumAimMagnitudeSquared)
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

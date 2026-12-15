using System;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class AimInputStrategy : IAimStrategy
{
    private readonly InputAction _aimAction;
    private InputDevice _inputDevice;
    private bool _enabled;

    protected AimInputStrategy(InputAction aimAction, int priority)
    {
        _aimAction = aimAction ?? throw new ArgumentNullException(nameof(aimAction));
        Priority = priority;
    }

    public event Action<IAimStrategy> BecameActive;
    public event Action<IAimStrategy> BecameUnavailable;

    public int Priority { get; }
    public bool IsAvailable { get; protected set; }

    public void Enable()
    {
        if (_enabled)
            return;

        _enabled = true;
        _aimAction.performed += HandleAimPerformed;
        InputSystem.onDeviceChange += HandleDeviceChange;

        if (_aimAction.enabled && _aimAction.controls.Count > 0)
        {
            _inputDevice = _aimAction.controls[0].device;
            HandleAimValue(_aimAction.ReadValue<Vector2>(), _inputDevice, false);
        }
    }

    public void Disable()
    {
        if (!_enabled)
            return;

        _enabled = false;
        _aimAction.performed -= HandleAimPerformed;
        InputSystem.onDeviceChange -= HandleDeviceChange;
        IsAvailable = false;
        _inputDevice = null;
    }

    public abstract bool TryGetAimDirection(Vector2 origin, out Vector2 direction);

    protected abstract void HandleAimValue(Vector2 value, InputDevice inputDevice, bool notify);

    protected void NotifyActive()
    {
        BecameActive?.Invoke(this);
    }

    protected void NotifyUnavailable()
    {
        IsAvailable = false;
        BecameUnavailable?.Invoke(this);
    }

    private void HandleAimPerformed(InputAction.CallbackContext context)
    {
        _inputDevice = context.control.device;
        HandleAimValue(context.ReadValue<Vector2>(), _inputDevice, true);
    }

    private void HandleDeviceChange(InputDevice inputDevice, InputDeviceChange change)
    {
        if (inputDevice != _inputDevice ||
            (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected))
        {
            return;
        }

        NotifyUnavailable();
        _inputDevice = null;
    }
}

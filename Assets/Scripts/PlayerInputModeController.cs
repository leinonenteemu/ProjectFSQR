using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput), typeof(PlayerHealth))]
public sealed class PlayerInputModeController : MonoBehaviour
{
    private const string UiActionMapName = "UI";

    private PlayerInput _playerInput;
    private PlayerHealth _playerHealth;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _playerHealth = GetComponent<PlayerHealth>();
        if (_playerInput.actions == null || _playerInput.actions.FindActionMap(UiActionMapName) == null)
        {
            Debug.LogError("PlayerInputModeController requires an input asset with a UI action map.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _playerHealth.Died += HandleDeath;
    }

    private void OnDisable()
    {
        _playerHealth.Died -= HandleDeath;
    }

    private void HandleDeath()
    {
        _playerInput.SwitchCurrentActionMap(UiActionMapName);
    }
}

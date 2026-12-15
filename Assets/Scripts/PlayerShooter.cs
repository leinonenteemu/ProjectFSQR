using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController), typeof(PlayerInput))]
public sealed class PlayerShooter : MonoBehaviour
{
    [SerializeField] private PlayerProjectile _projectilePrefab;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private Camera _aimCamera;
    [SerializeField, Min(0f)] private float _projectileSpeed = 12f;
    [SerializeField, Min(0.01f)] private float _shotsPerSecond = 5f;

    private PlayerController _playerController;
    private PlayerInput _playerInput;
    private Collider2D _sourceCollider;
    private InputAction _shootAction;
    private IAimStrategy[] _aimStrategies;
    private IAimStrategy _activeAimStrategy;
    private Coroutine _fireCoroutine;
    private WaitForSeconds _shotInterval;
    private bool _fireHeld;
    private Vector2 _lastAimDirection = Vector2.up;

    private void Awake()
    {
        _playerController = GetComponent<PlayerController>();
        _playerInput = GetComponent<PlayerInput>();
        _sourceCollider = GetComponent<Collider2D>();
        if (_aimCamera == null)
            _aimCamera = Camera.main;

        if (_projectilePrefab == null || _aimCamera == null || _playerInput.actions == null)
        {
            Debug.LogError(
                "PlayerShooter requires a projectile prefab, aim camera, and configured PlayerInput actions.",
                this);
            enabled = false;
            return;
        }

        InputActionMap playerActionMap = _playerInput.actions.FindActionMap("Player");
        if (playerActionMap == null)
        {
            Debug.LogError("PlayerShooter requires a 'Player' action map.", this);
            enabled = false;
            return;
        }

        _shootAction = playerActionMap.FindAction("Shoot");
        if (_shootAction == null)
        {
            Debug.LogError("PlayerShooter requires a 'Shoot' action in the 'Player' action map.", this);
            enabled = false;
            return;
        }

        _aimStrategies = new AimStrategyFactory().Create(playerActionMap, _aimCamera);
        _shotInterval = new WaitForSeconds(1f / Mathf.Max(0.01f, _shotsPerSecond));
    }

    private void OnEnable()
    {
        if (_shootAction == null)
            return;

        _playerController.StateChanged += HandleStateChanged;
        _shootAction.performed += HandleShootPerformed;
        _shootAction.canceled += HandleShootCanceled;
        for (int i = 0; i < _aimStrategies.Length; i++)
        {
            _aimStrategies[i].BecameActive += HandleAimStrategyActivated;
            _aimStrategies[i].BecameUnavailable += HandleAimStrategyUnavailable;
            _aimStrategies[i].Enable();
        }

        SelectInitialAimStrategy();
        if (_shootAction.enabled && _shootAction.IsPressed())
            _fireHeld = true;
        HandleStateChanged(_playerController.State);
    }

    private void Start()
    {
        if (_shootAction != null && _shootAction.enabled && _shootAction.IsPressed())
        {
            _fireHeld = true;
            TryStartFiring();
        }
    }

    private void OnDisable()
    {
        if (_playerController != null)
            _playerController.StateChanged -= HandleStateChanged;
        if (_shootAction != null)
        {
            _shootAction.performed -= HandleShootPerformed;
            _shootAction.canceled -= HandleShootCanceled;
        }

        StopFiring();
        _fireHeld = false;
        if (_aimStrategies == null)
            return;

        for (int i = 0; i < _aimStrategies.Length; i++)
        {
            _aimStrategies[i].BecameActive -= HandleAimStrategyActivated;
            _aimStrategies[i].BecameUnavailable -= HandleAimStrategyUnavailable;
            _aimStrategies[i].Disable();
        }
    }

    private void HandleShootPerformed(InputAction.CallbackContext context)
    {
        _fireHeld = true;
        TryStartFiring();
    }

    private void HandleShootCanceled(InputAction.CallbackContext context)
    {
        _fireHeld = false;
        StopFiring();
    }

    private void HandleStateChanged(PlayerController.MovementState state)
    {
        if (state == PlayerController.MovementState.Walking)
            TryStartFiring();
        else
            StopFiring();
    }

    private void HandleAimStrategyActivated(IAimStrategy strategy)
    {
        _activeAimStrategy = strategy;
    }

    private void HandleAimStrategyUnavailable(IAimStrategy strategy)
    {
        if (_activeAimStrategy != strategy)
            return;

        _activeAimStrategy = null;
        SelectInitialAimStrategy();
    }

    private void SelectInitialAimStrategy()
    {
        _activeAimStrategy = null;
        int highestPriority = int.MinValue;
        for (int i = 0; i < _aimStrategies.Length; i++)
        {
            IAimStrategy strategy = _aimStrategies[i];
            if (strategy.IsAvailable && strategy.Priority > highestPriority)
            {
                _activeAimStrategy = strategy;
                highestPriority = strategy.Priority;
            }
        }
    }

    private void TryStartFiring()
    {
        if (!_fireHeld ||
            _playerController.State != PlayerController.MovementState.Walking ||
            _playerController.IsDead ||
            _fireCoroutine != null)
        {
            return;
        }

        _fireCoroutine = StartCoroutine(FireWhileHeld());
    }

    private void StopFiring()
    {
        if (_fireCoroutine == null)
            return;

        StopCoroutine(_fireCoroutine);
        _fireCoroutine = null;
    }

    private IEnumerator FireWhileHeld()
    {
        while (_fireHeld &&
               !_playerController.IsDead &&
               _playerController.State == PlayerController.MovementState.Walking)
        {
            Fire();
            yield return _shotInterval;
        }

        _fireCoroutine = null;
    }

    private void Fire()
    {
        if (_activeAimStrategy != null &&
            _activeAimStrategy.TryGetAimDirection(transform.position, out Vector2 aimDirection))
        {
            _lastAimDirection = aimDirection;
        }

        Vector3 spawnPosition = _firePoint != null ? _firePoint.position : transform.position;
        PlayerProjectile projectile = Instantiate(_projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.Launch(_lastAimDirection, _projectileSpeed, _sourceCollider);
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectFSQR.Player
{
    public enum PlayerMovementState
    {
        Walking,
        Flying
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController2D : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Camera aimCamera;

        [Header("Walkable Areas")]
        [SerializeField] private WalkableArea2D[] walkableAreas;
        [SerializeField, Min(0f)] private float walkableFootprintInset = 0.02f;
        [SerializeField, Min(0.01f)] private float walkablePathStep = 0.05f;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkingSpeed = 4f;
        [SerializeField, Min(0f)] private float flightMaxSpeed = 8f;
        [SerializeField, Min(0f)] private float flightAcceleration = 32f;
        [SerializeField, Min(0f)] private float flightBraking = 48f;

        [Header("Visual Feedback")]
        [SerializeField] private Color walkingColor = Color.white;
        [SerializeField] private Color flyingColor = new Color(0.25f, 0.8f, 1f, 1f);
        [SerializeField] private Color deadColor = new Color(0.35f, 0.35f, 0.35f, 1f);

        [Header("Flight Energy")]
        [SerializeField, Min(0f)] private float maxFlightEnergy = 5f;
        [SerializeField, Min(0f)] private float flightEnergyDrainPerSecond = 1f;
        [SerializeField, Min(0f)] private float energyRegenerationDelay = 1.5f;
        [SerializeField, Min(0f)] private float energyRegenerationPerSecond = 1f;

        [Header("Runtime Status")]
        [SerializeField] private PlayerMovementState _currentState = PlayerMovementState.Walking;
        [SerializeField] private float _currentFlightEnergy;
        [SerializeField] private bool _isDead;

        private Rigidbody2D _body;
        private Collider2D _playerCollider;
        private SpriteRenderer _spriteRenderer;
        private InputAction _moveAction;
        private InputAction _flightToggleAction;
        private InputAction _attackAction;
        private InputAction _aimAction;
        private bool _initialized;
        private float _regenerationDelayRemaining;
        private Vector2 _aimDirection = Vector2.right;

        public PlayerMovementState CurrentState => _currentState;
        public float CurrentFlightEnergy => _currentFlightEnergy;
        public bool IsDead => _isDead;
        public bool CanShoot => !_isDead && _currentState == PlayerMovementState.Walking;
        public Vector2 AimDirection => _aimDirection;

        public event Action<PlayerMovementState> MovementStateChanged;
        public event Action<Vector2> ShotRequested;
        public event Action Died;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _playerCollider = GetComponent<Collider2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_playerCollider == null)
            {
                Debug.LogError("PlayerController2D requires a Collider2D on the player.", this);
                enabled = false;
                return;
            }

            if (!TryResolveActions())
            {
                enabled = false;
                return;
            }

            if (aimCamera == null)
            {
                aimCamera = Camera.main;
            }

            if (aimCamera == null)
            {
                Debug.LogError("PlayerController2D requires an aim camera or a MainCamera-tagged camera.", this);
            }

            _body.gravityScale = 0f;
            _body.linearDamping = 0f;
            _body.constraints |= RigidbodyConstraints2D.FreezeRotation;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _currentFlightEnergy = maxFlightEnergy;
            _initialized = true;
            UpdateVisualFeedback();
        }

        private void OnEnable()
        {
            if (!_initialized)
            {
                return;
            }

            _flightToggleAction.performed += OnFlightToggle;
            _attackAction.performed += OnAttack;
            _moveAction.Enable();
            _flightToggleAction.Enable();
            _attackAction.Enable();
            _aimAction.Enable();
        }

        private void OnDisable()
        {
            if (_flightToggleAction != null)
            {
                _flightToggleAction.performed -= OnFlightToggle;
                _flightToggleAction.Disable();
            }

            if (_attackAction != null)
            {
                _attackAction.performed -= OnAttack;
                _attackAction.Disable();
            }

            _moveAction?.Disable();
            _aimAction?.Disable();

            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        private void Start()
        {
            if (_initialized && !IsFootprintWalkable(_body.position))
            {
                Debug.LogError("Player must start inside a configured walkable area.", this);
                BeginDeath();
            }
        }

        private void FixedUpdate()
        {
            if (!_initialized || _isDead)
            {
                if (_body != null)
                {
                    _body.linearVelocity = Vector2.zero;
                }

                return;
            }

            float deltaTime = Time.fixedDeltaTime;

            if (_currentState == PlayerMovementState.Walking &&
                !IsFootprintWalkable(_body.position))
            {
                BeginDeath();
                return;
            }

            UpdateFlightEnergy(deltaTime);
            if (_isDead)
            {
                return;
            }

            Vector2 movementInput = Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f);
            if (_currentState == PlayerMovementState.Walking)
            {
                Vector2 desiredVelocity = movementInput * walkingSpeed;
                _body.linearVelocity = ConstrainWalkingVelocity(desiredVelocity, deltaTime);
                return;
            }

            Vector2 desiredFlightVelocity = movementInput * flightMaxSpeed;
            float response = movementInput.sqrMagnitude > 0f ? flightAcceleration : flightBraking;
            _body.linearVelocity = Vector2.MoveTowards(
                _body.linearVelocity,
                desiredFlightVelocity,
                response * deltaTime);
        }

        private bool TryResolveActions()
        {
            if (inputActions == null)
            {
                Debug.LogError("Assign the Input Actions asset to PlayerController2D.", this);
                return false;
            }

            InputActionMap playerMap = inputActions.FindActionMap("Player", false);
            if (playerMap == null)
            {
                Debug.LogError("The assigned Input Actions asset has no Player action map.", this);
                return false;
            }

            _moveAction = playerMap.FindAction("Move", false);
            _flightToggleAction = playerMap.FindAction("Jump", false);
            _attackAction = playerMap.FindAction("Attack", false);
            _aimAction = playerMap.FindAction("Aim", false);

            if (_moveAction == null ||
                _flightToggleAction == null ||
                _attackAction == null ||
                _aimAction == null)
            {
                Debug.LogError("The Player action map must contain Move, Jump, Attack, and Aim actions.", this);
                return false;
            }

            return true;
        }

        private void OnFlightToggle(InputAction.CallbackContext context)
        {
            if (_isDead)
            {
                return;
            }

            if (_currentState == PlayerMovementState.Walking)
            {
                if (_currentFlightEnergy > 0f)
                {
                    SetMovementState(PlayerMovementState.Flying);
                }

                return;
            }

            if (IsFootprintWalkable(_body.position))
            {
                SetMovementState(PlayerMovementState.Walking);
            }
            else
            {
                BeginDeath();
            }
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            if (CanShoot && TryGetAimDirection(out Vector2 direction))
            {
                _aimDirection = direction;
                ShotRequested?.Invoke(direction);
            }
        }

        private void UpdateFlightEnergy(float deltaTime)
        {
            if (_currentState == PlayerMovementState.Flying)
            {
                _currentFlightEnergy = Mathf.Max(
                    0f,
                    _currentFlightEnergy - flightEnergyDrainPerSecond * deltaTime);

                if (_currentFlightEnergy <= 0f)
                {
                    if (IsFootprintWalkable(_body.position))
                    {
                        SetMovementState(PlayerMovementState.Walking);
                    }
                    else
                    {
                        BeginDeath();
                    }
                }

                return;
            }

            if (_currentFlightEnergy >= maxFlightEnergy)
            {
                return;
            }

            if (_regenerationDelayRemaining > 0f)
            {
                _regenerationDelayRemaining = Mathf.Max(
                    0f,
                    _regenerationDelayRemaining - deltaTime);
                return;
            }

            _currentFlightEnergy = Mathf.Min(
                maxFlightEnergy,
                _currentFlightEnergy + energyRegenerationPerSecond * deltaTime);
        }

        private Vector2 ConstrainWalkingVelocity(Vector2 desiredVelocity, float deltaTime)
        {
            Vector2 start = _body.position;
            Vector2 displacement = desiredVelocity * deltaTime;
            if (IsWalkablePath(start, displacement))
            {
                return desiredVelocity;
            }

            Vector2 xDisplacement = new Vector2(displacement.x, 0f);
            Vector2 yDisplacement = new Vector2(0f, displacement.y);
            Vector2 acceptedDisplacement = Vector2.zero;

            if (Mathf.Abs(displacement.x) >= Mathf.Abs(displacement.y))
            {
                TryAcceptAxisMove(start, xDisplacement, ref acceptedDisplacement);
                TryAcceptAxisMove(start, yDisplacement, ref acceptedDisplacement);
            }
            else
            {
                TryAcceptAxisMove(start, yDisplacement, ref acceptedDisplacement);
                TryAcceptAxisMove(start, xDisplacement, ref acceptedDisplacement);
            }

            return acceptedDisplacement / deltaTime;
        }

        private void TryAcceptAxisMove(
            Vector2 start,
            Vector2 axisDisplacement,
            ref Vector2 acceptedDisplacement)
        {
            if (IsWalkablePath(start + acceptedDisplacement, axisDisplacement))
            {
                acceptedDisplacement += axisDisplacement;
            }
        }

        private bool IsWalkablePath(Vector2 start, Vector2 displacement)
        {
            int steps = Mathf.Max(
                1,
                Mathf.CeilToInt(displacement.magnitude / Mathf.Max(walkablePathStep, 0.01f)));

            for (int step = 1; step <= steps; step++)
            {
                Vector2 candidate = start + displacement * (step / (float)steps);
                if (!IsFootprintWalkable(candidate))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsFootprintWalkable(Vector2 bodyPosition)
        {
            if (walkableAreas == null || walkableAreas.Length == 0)
            {
                return false;
            }

            Bounds bounds = _playerCollider.bounds;
            Vector2 centerOffset = (Vector2)bounds.center - _body.position;
            Vector2 center = bodyPosition + centerOffset;
            Vector2 extents = new Vector2(
                Mathf.Max(0f, bounds.extents.x - walkableFootprintInset),
                Mathf.Max(0f, bounds.extents.y - walkableFootprintInset));

            Vector2 bottomLeft = center + new Vector2(-extents.x, -extents.y);
            Vector2 bottomRight = center + new Vector2(extents.x, -extents.y);
            Vector2 topLeft = center + new Vector2(-extents.x, extents.y);
            Vector2 topRight = center + new Vector2(extents.x, extents.y);

            return IsPointWalkable(center) &&
                   IsWalkableEdge(bottomLeft, bottomRight) &&
                   IsWalkableEdge(bottomRight, topRight) &&
                   IsWalkableEdge(topRight, topLeft) &&
                   IsWalkableEdge(topLeft, bottomLeft);
        }

        private bool IsWalkableEdge(Vector2 start, Vector2 end)
        {
            Vector2 edge = end - start;
            int steps = Mathf.Max(
                1,
                Mathf.CeilToInt(edge.magnitude / Mathf.Max(walkablePathStep, 0.01f)));

            for (int step = 0; step <= steps; step++)
            {
                if (!IsPointWalkable(start + edge * (step / (float)steps)))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsPointWalkable(Vector2 point)
        {
            for (int i = 0; i < walkableAreas.Length; i++)
            {
                if (walkableAreas[i] != null && walkableAreas[i].ContainsPoint(point))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetAimDirection(out Vector2 direction)
        {
            direction = Vector2.zero;
            if (aimCamera == null || _aimAction == null)
            {
                return false;
            }

            Vector2 pointerPosition = _aimAction.ReadValue<Vector2>();
            Ray pointerRay = aimCamera.ScreenPointToRay(
                new Vector3(pointerPosition.x, pointerPosition.y, 0f));
            Plane playerPlane = new Plane(
                Vector3.forward,
                new Vector3(0f, 0f, transform.position.z));

            if (!playerPlane.Raycast(pointerRay, out float distance) || distance < 0f)
            {
                return false;
            }

            Vector3 worldPoint = pointerRay.GetPoint(distance);
            Vector2 aimOffset = (Vector2)worldPoint - _body.position;
            if (aimOffset.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            direction = aimOffset.normalized;
            return true;
        }

        private void SetMovementState(PlayerMovementState state)
        {
            if (CurrentState == state)
            {
                return;
            }

            _currentState = state;
            if (state == PlayerMovementState.Walking)
            {
                _regenerationDelayRemaining = energyRegenerationDelay;
                _body.linearVelocity = Vector2.ClampMagnitude(_body.linearVelocity, walkingSpeed);
            }
            else
            {
                _regenerationDelayRemaining = 0f;
            }

            MovementStateChanged?.Invoke(state);
            UpdateVisualFeedback();
        }

        private void BeginDeath()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;
            _body.linearVelocity = Vector2.zero;
            UpdateVisualFeedback();
            Died?.Invoke();
        }

        private void UpdateVisualFeedback()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            _spriteRenderer.color = _isDead
                ? deadColor
                : _currentState == PlayerMovementState.Flying
                    ? flyingColor
                    : walkingColor;
        }

        private void OnValidate()
        {
            walkingSpeed = Mathf.Max(0f, walkingSpeed);
            flightMaxSpeed = Mathf.Max(0f, flightMaxSpeed);
            flightAcceleration = Mathf.Max(0f, flightAcceleration);
            flightBraking = Mathf.Max(0f, flightBraking);
            maxFlightEnergy = Mathf.Max(0f, maxFlightEnergy);
            flightEnergyDrainPerSecond = Mathf.Max(0f, flightEnergyDrainPerSecond);
            energyRegenerationDelay = Mathf.Max(0f, energyRegenerationDelay);
            energyRegenerationPerSecond = Mathf.Max(0f, energyRegenerationPerSecond);
            walkableFootprintInset = Mathf.Max(0f, walkableFootprintInset);
            walkablePathStep = Mathf.Max(0.01f, walkablePathStep);
        }
    }
}

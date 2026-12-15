using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerHealth))]
public sealed class PlayerController : MonoBehaviour
{
    public enum MovementState
    {
        Walking,
        Flying,
        FlightDecay
    }

    [SerializeField] private PlayerMovementConfig movementConfig;
    [SerializeField] private LayerMask landingPadLayerMask;
    [SerializeField] private Camera gameplayCamera;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private PlayerHealth health;
    private Vector2 movementInput;
    private ContactFilter2D landingPadFilter;
    private readonly Collider2D[] landingPadResults = new Collider2D[1];
    private float flightDecayElapsed;

    public MovementState State { get; private set; } = MovementState.Walking;
    public float Energy { get; private set; }
    public float MaximumEnergy => movementConfig.MaximumEnergy;
    public bool IsDead => health != null && health.IsDead;
    public event Action<MovementState> StateChanged;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        health = GetComponent<PlayerHealth>();
        if (movementConfig == null || landingPadLayerMask.value == 0 || gameplayCamera == null || bodyCollider == null)
        {
            Debug.LogError(
                "PlayerController requires a movement config, landing-pad layer mask, camera, and collider.",
                this);
            enabled = false;
            return;
        }

        ConfigureLandingPadFilter();
        health.Died += HandleDeath;
        body.gravityScale = 0f;
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        Energy = movementConfig.MaximumEnergy;
    }

    private void Update()
    {
        if (IsDead)
            return;

        ReadMovementInput();
        ReadFlightToggle();
        TickEnergy(Time.deltaTime);
        CheckLandingState();
    }

    private void FixedUpdate()
    {
        ApplyMovement(Time.fixedDeltaTime);
    }

    internal void ApplyMovement(float deltaTime)
    {
        if (IsDead)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        deltaTime = Mathf.Max(0f, deltaTime);
        if (State == MovementState.Walking)
        {
            Vector2 targetVelocity =
                Vector2.ClampMagnitude(movementInput, 1f) * movementConfig.WalkingSpeed;
            float acceleration = movementInput.sqrMagnitude > 0f
                ? movementConfig.WalkingAcceleration
                : movementConfig.WalkingDeceleration;
            body.linearVelocity = Vector2.MoveTowards(
                body.linearVelocity,
                targetVelocity,
                acceleration * deltaTime);
        }
        else
        {
            float speedMultiplier = State == MovementState.FlightDecay
                ? GetFlightDecaySpeedMultiplier()
                : 1f;
            float targetHorizontalSpeed =
                movementInput.x * movementConfig.MaximumHorizontalFlightSpeed * speedMultiplier;
            float targetClimbSpeed = movementInput.y >= 0f
                ? Mathf.Lerp(
                    movementConfig.BaselineClimbSpeed,
                    movementConfig.MaximumClimbSpeed,
                    movementInput.y)
                : Mathf.Lerp(
                    movementConfig.BaselineClimbSpeed,
                    movementConfig.MinimumClimbSpeed,
                    -movementInput.y);
            targetClimbSpeed *= speedMultiplier;

            Vector2 velocity = body.linearVelocity;
            velocity.x = Mathf.MoveTowards(
                velocity.x,
                targetHorizontalSpeed,
                movementConfig.HorizontalFlightAcceleration * deltaTime);
            velocity.y = Mathf.MoveTowards(
                velocity.y,
                targetClimbSpeed,
                movementConfig.VerticalFlightAcceleration * deltaTime);
            body.linearVelocity = velocity;
        }

        KeepPlayerInView();
    }

    private void OnDestroy()
    {
        if (health != null)
            health.Died -= HandleDeath;
    }

    internal void ReadMovementInput()
    {
        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.wKey.isPressed) input.y += 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            if (stick.sqrMagnitude > input.sqrMagnitude)
                input = stick;
        }

        movementInput = new Vector2(
            Mathf.Clamp(input.x, -1f, 1f),
            Mathf.Clamp(input.y, -1f, 1f));
    }

    internal void SetMovementConfig(PlayerMovementConfig config)
    {
        if (config == null)
            throw new ArgumentNullException(nameof(config));

        movementConfig = config;
    }

    internal void SetLandingPadLayerMask(LayerMask layerMask)
    {
        landingPadLayerMask = layerMask;
        ConfigureLandingPadFilter();
    }

    internal void SetGameplayCamera(Camera camera)
    {
        gameplayCamera = camera;
    }

    internal void ReadFlightToggle()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.spaceKey.wasPressedThisFrame)
            return;

        ToggleFlight();
    }

    internal void ToggleFlight()
    {
        if (IsDead)
            return;

        if (State == MovementState.Walking)
        {
            if (Energy > 0f && IsOnLandingPad())
                SetState(MovementState.Flying);
        }
        else if (State == MovementState.Flying)
        {
            if (IsOnLandingPad())
                Land();
            else
                BeginFlightDecay();
        }
    }

    internal void TickEnergy(float deltaTime)
    {
        if (IsDead)
            return;

        deltaTime = Mathf.Max(0f, deltaTime);
        if (State == MovementState.Walking)
        {
            Energy = Mathf.Min(
                movementConfig.MaximumEnergy,
                Energy + movementConfig.WalkingEnergyRechargePerSecond * deltaTime);
            return;
        }

        Energy = Mathf.Max(0f, Energy - movementConfig.FlyingEnergyDrainPerSecond * deltaTime);
        if (State == MovementState.Flying && Energy <= 0f)
        {
            if (IsOnLandingPad())
                Land();
            else
                BeginFlightDecay();
        }
        else if (State == MovementState.FlightDecay)
        {
            flightDecayElapsed += deltaTime;
        }
    }

    internal bool IsOnLandingPad()
    {
        return Physics2D.OverlapPoint(body.position, landingPadFilter, landingPadResults) > 0;
    }

    internal void CheckLandingState()
    {
        if (IsDead)
            return;

        bool onLandingPad = IsOnLandingPad();
        if (State == MovementState.Walking && !onLandingPad)
        {
            health.Die();
        }
        else if (State == MovementState.FlightDecay)
        {
            if (onLandingPad)
            {
                Land();
            }
            else if (flightDecayElapsed >= movementConfig.FlightDecayDuration)
            {
                health.Die();
            }
        }
    }

    private void ConfigureLandingPadFilter()
    {
        landingPadFilter = new ContactFilter2D();
        landingPadFilter.SetLayerMask(landingPadLayerMask);
        landingPadFilter.useTriggers = true;
    }

    private float GetFlightDecaySpeedMultiplier()
    {
        float normalizedTime = Mathf.Clamp01(flightDecayElapsed / movementConfig.FlightDecayDuration);
        return Mathf.Clamp01(movementConfig.FlightDecaySpeedCurve.Evaluate(normalizedTime));
    }

    private void BeginFlightDecay()
    {
        SetState(MovementState.FlightDecay);
        flightDecayElapsed = 0f;
    }

    private void Land()
    {
        SetState(MovementState.Walking);
        flightDecayElapsed = 0f;
        body.linearVelocity = new Vector2(
            Mathf.Clamp(body.linearVelocity.x, -movementConfig.WalkingSpeed, movementConfig.WalkingSpeed),
            0f);
    }

    private void SetState(MovementState state)
    {
        if (State == state)
            return;

        State = state;
        StateChanged?.Invoke(state);
    }

    private void KeepPlayerInView()
    {
        if (gameplayCamera == null || bodyCollider == null)
            return;

        float cameraDistance = Mathf.Abs(gameplayCamera.transform.position.z - transform.position.z);
        Vector3 bottomLeft = gameplayCamera.ViewportToWorldPoint(new Vector3(0f, 0f, cameraDistance));
        Vector3 topRight = gameplayCamera.ViewportToWorldPoint(new Vector3(1f, 1f, cameraDistance));
        Bounds colliderBounds = bodyCollider.bounds;
        float minimumX = bottomLeft.x + colliderBounds.extents.x;
        float maximumX = topRight.x - colliderBounds.extents.x;
        float minimumY = bottomLeft.y + colliderBounds.extents.y;

        Vector2 position = body.position;
        Vector2 velocity = body.linearVelocity;
        bool positionChanged = false;
        if (position.x < minimumX)
        {
            position.x = minimumX;
            velocity.x = Mathf.Max(0f, velocity.x);
            positionChanged = true;
        }
        else if (position.x > maximumX)
        {
            position.x = maximumX;
            velocity.x = Mathf.Min(0f, velocity.x);
            positionChanged = true;
        }

        if (position.y < minimumY)
        {
            position.y = minimumY;
            velocity.y = Mathf.Max(0f, velocity.y);
            positionChanged = true;
        }

        if (positionChanged)
            body.position = position;

        body.linearVelocity = velocity;
    }

    private void HandleDeath()
    {
        movementInput = Vector2.zero;
        body.linearVelocity = Vector2.zero;
    }
}

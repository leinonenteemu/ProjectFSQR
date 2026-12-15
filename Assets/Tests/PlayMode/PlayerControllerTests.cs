using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerControllerTests : InputTestFixture
{
    private readonly List<GameObject> landingPadObjects = new List<GameObject>();
    private GameObject playerObject;
    private GameObject cameraObject;
    private Rigidbody2D body;
    private PlayerHealth health;
    private PlayerController controller;
    private PlayerMovementConfig movementConfig;
    private Camera gameplayCamera;
    private Keyboard testKeyboard;
    private int landingPadLayer;

    [SetUp]
    public void SetUp()
    {
        landingPadLayer = LayerMask.NameToLayer("LandingPad");
        Assert.That(landingPadLayer, Is.GreaterThanOrEqualTo(0));

        playerObject = new GameObject("Test Player");
        playerObject.SetActive(false);
        body = playerObject.AddComponent<Rigidbody2D>();
        playerObject.AddComponent<BoxCollider2D>();
        health = playerObject.AddComponent<PlayerHealth>();
        controller = playerObject.AddComponent<PlayerController>();
        movementConfig = ScriptableObject.CreateInstance<PlayerMovementConfig>();

        cameraObject = new GameObject("Test Camera");
        gameplayCamera = cameraObject.AddComponent<Camera>();
        gameplayCamera.orthographic = true;
        gameplayCamera.orthographicSize = 5.625f;
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        controller.SetMovementConfig(movementConfig);
        controller.SetLandingPadLayerMask(1 << landingPadLayer);
        controller.SetGameplayCamera(gameplayCamera);
        testKeyboard = InputSystem.AddDevice<Keyboard>();
        playerObject.SetActive(true);
        CreateLandingPad(Vector2.zero, 2.5f);
    }

    [TearDown]
    public override void TearDown()
    {
        foreach (GameObject landingPad in landingPadObjects)
        {
            if (landingPad != null)
                Object.DestroyImmediate(landingPad);
        }

        landingPadObjects.Clear();
        if (playerObject != null)
            Object.DestroyImmediate(playerObject);
        if (cameraObject != null)
            Object.DestroyImmediate(cameraObject);
        if (movementConfig != null)
            Object.DestroyImmediate(movementConfig);

        base.TearDown();
    }

    [Test]
    public void WalkingInputAcceleratesToTopSpeedAndDeceleratesWhenReleased()
    {
        Press(testKeyboard.dKey);
        controller.ReadMovementInput();

        controller.ApplyMovement(0.1f);
        Assert.That(body.linearVelocity.x, Is.EqualTo(movementConfig.WalkingAcceleration * 0.1f).Within(0.001f));

        controller.ApplyMovement(0.1f);
        Assert.That(body.linearVelocity.x, Is.EqualTo(movementConfig.WalkingSpeed).Within(0.001f));

        Release(testKeyboard.dKey);
        controller.ReadMovementInput();
        controller.ApplyMovement(0.1f);

        float expectedSpeed = movementConfig.WalkingSpeed - movementConfig.WalkingDeceleration * 0.1f;
        Assert.That(body.linearVelocity.x, Is.EqualTo(expectedSpeed).Within(0.001f));
    }

    [Test]
    public void FlyingHorizontalInputAcceleratesWithoutReducingBaselineClimb()
    {
        controller.ToggleFlight();
        Press(testKeyboard.dKey);
        controller.ReadMovementInput();

        controller.ApplyMovement(0.25f);

        Assert.That(body.linearVelocity.x, Is.EqualTo(movementConfig.HorizontalFlightAcceleration * 0.25f).Within(0.001f));
        Assert.That(body.linearVelocity.y, Is.EqualTo(movementConfig.BaselineClimbSpeed).Within(0.001f));

        controller.ApplyMovement(1f);

        Assert.That(body.linearVelocity.x, Is.EqualTo(movementConfig.MaximumHorizontalFlightSpeed).Within(0.001f));
        Assert.That(body.linearVelocity.y, Is.EqualTo(movementConfig.BaselineClimbSpeed).Within(0.001f));
    }

    [Test]
    public void FlyingVerticalInputBoostsAndSlowsWithoutReversingClimb()
    {
        controller.ToggleFlight();
        Press(testKeyboard.wKey);
        controller.ReadMovementInput();
        controller.ApplyMovement(1f);

        Assert.That(body.linearVelocity.y, Is.EqualTo(movementConfig.MaximumClimbSpeed).Within(0.001f));

        Release(testKeyboard.wKey);
        Press(testKeyboard.sKey);
        controller.ReadMovementInput();
        controller.ApplyMovement(1f);

        Assert.That(body.linearVelocity.y, Is.EqualTo(movementConfig.MinimumClimbSpeed).Within(0.001f));
        Assert.That(body.linearVelocity.y, Is.GreaterThan(0f));
    }

    [Test]
    public void StateChangedNotifiesOnEachMovementStateTransition()
    {
        List<PlayerController.MovementState> states = new List<PlayerController.MovementState>();
        controller.StateChanged += states.Add;

        controller.ToggleFlight();
        body.position = new Vector2(6f, 0f);
        controller.ToggleFlight();
        CreateLandingPad(body.position, 2f);
        Physics2D.SyncTransforms();
        controller.CheckLandingState();

        CollectionAssert.AreEqual(
            new[]
            {
                PlayerController.MovementState.Flying,
                PlayerController.MovementState.FlightDecay,
                PlayerController.MovementState.Walking
            },
            states);
    }

    [Test]
    public void LandingPadQueryOnlyMatchesTheConfiguredLayer()
    {
        body.position = new Vector2(6f, 0f);
        GameObject ignoredPad = CreateCircleCollider(Vector2.zero, 2f, 0);
        Physics2D.SyncTransforms();

        Assert.That(controller.IsOnLandingPad(), Is.False);

        CreateLandingPad(new Vector2(6f, 0f), 2f);
        Physics2D.SyncTransforms();

        Assert.That(controller.IsOnLandingPad(), Is.True);
    }

    [Test]
    public void PlayerIsKeptInsideHorizontalAndLowerViewportBounds()
    {
        float cameraDistance = Mathf.Abs(gameplayCamera.transform.position.z - playerObject.transform.position.z);
        Vector3 bottomLeft = gameplayCamera.ViewportToWorldPoint(new Vector3(0f, 0f, cameraDistance));
        float expectedMinimumX = bottomLeft.x + 0.5f;
        float expectedMinimumY = bottomLeft.y + 0.5f;
        body.position = new Vector2(expectedMinimumX - 1f, expectedMinimumY - 1f);
        body.linearVelocity = Vector2.left + Vector2.down;
        Physics2D.SyncTransforms();

        controller.ApplyMovement(0f);

        Assert.That(body.position.x, Is.EqualTo(expectedMinimumX).Within(0.001f));
        Assert.That(body.position.y, Is.EqualTo(expectedMinimumY).Within(0.001f));
        Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
    }

    [Test]
    public void SpaceOutsidePadStartsFlightDecayAndCurveReducesSpeed()
    {
        controller.ToggleFlight();
        body.position = new Vector2(6f, 0f);
        body.linearVelocity = Vector2.up * movementConfig.MaximumClimbSpeed;

        controller.ToggleFlight();

        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.FlightDecay));
        Assert.That(controller.IsDead, Is.False);

        controller.TickEnergy(movementConfig.FlightDecayDuration * 0.5f);
        controller.ApplyMovement(1f);

        float multiplier = movementConfig.FlightDecaySpeedCurve.Evaluate(0.5f);
        Assert.That(body.linearVelocity.y, Is.EqualTo(movementConfig.BaselineClimbSpeed * multiplier).Within(0.001f));
    }

    [Test]
    public void FlightDecayAutomaticallyLandsWhenPlayerReachesPad()
    {
        controller.ToggleFlight();
        body.position = new Vector2(6f, 0f);
        controller.ToggleFlight();
        CreateLandingPad(body.position, 2f);
        Physics2D.SyncTransforms();

        controller.CheckLandingState();

        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Walking));
        Assert.That(body.linearVelocity.y, Is.EqualTo(0f));
    }

    [Test]
    public void EnergyDepletionOnPadReturnsToWalking()
    {
        controller.ToggleFlight();
        controller.TickEnergy(10f);

        Assert.That(controller.Energy, Is.EqualTo(0f));
        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Walking));
    }

    [Test]
    public void EnergyDepletionOffPadStartsDecayThenKillsPlayerAtExpiry()
    {
        controller.ToggleFlight();
        body.position = new Vector2(6f, 0f);

        controller.TickEnergy(10f);

        Assert.That(controller.Energy, Is.EqualTo(0f));
        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.FlightDecay));
        Assert.That(controller.IsDead, Is.False);

        controller.TickEnergy(movementConfig.FlightDecayDuration);
        controller.CheckLandingState();

        Assert.That(controller.IsDead, Is.True);
    }

    [Test]
    public void WalkingOutsideAllLandingPadsKillsPlayer()
    {
        body.position = new Vector2(6f, 0f);

        controller.CheckLandingState();

        Assert.That(health.IsDead, Is.True);
    }

    [Test]
    public void JumpPressWithEnergy_EntersFlyingAndDisablesShooting()
    {
        controller.ToggleFlight();

        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Flying));
        Assert.That(controller.Energy, Is.GreaterThan(0f));
    }

    [Test]
    public void JumpPressAtZeroEnergy_StaysWalking()
    {
        controller.ToggleFlight();
        controller.TickEnergy(10f);
        controller.ToggleFlight();

        Assert.That(controller.Energy, Is.EqualTo(0f));
        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Walking));
    }

    [Test]
    public void JumpPressWhileFlyingOnPad_ReturnsToWalking()
    {
        controller.ToggleFlight();
        controller.ToggleFlight();

        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Walking));
        Assert.That(controller.Energy, Is.GreaterThan(0f));
    }

    [Test]
    public void SpaceKeyPress_TogglesFlightOnlyOnPressEdge()
    {
        Press(testKeyboard.spaceKey);
        controller.ReadFlightToggle();
        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Flying));

        InputSystem.Update();
        controller.ReadFlightToggle();
        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Flying));

        Release(testKeyboard.spaceKey);
        Press(testKeyboard.spaceKey);
        controller.ReadFlightToggle();

        Assert.That(controller.State, Is.EqualTo(PlayerController.MovementState.Walking));
    }

    [TestCase(3f)]
    [TestCase(5f)]
    public void DamageReducingHealthToZeroOrBelow_KillsPlayer(float damage)
    {
        health.TakeDamage(damage);

        Assert.That(health.CurrentHealth, Is.EqualTo(0f));
        Assert.That(health.IsDead, Is.True);
        Assert.That(controller.IsDead, Is.True);
    }

    [Test]
    public void DamageAfterDeath_DoesNotChangeHealthOrRaiseDeathAgain()
    {
        int deathCount = 0;
        health.Died += () => deathCount++;

        health.TakeDamage(health.CurrentHealth);
        health.TakeDamage(2f);

        Assert.That(health.CurrentHealth, Is.EqualTo(0f));
        Assert.That(deathCount, Is.EqualTo(1));
    }

    [Test]
    public void DamageAfterDeath_StopsMovementAndMarksPlayerDead()
    {
        body.linearVelocity = Vector2.right * 5f;

        health.Die();

        Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(controller.IsDead, Is.True);
    }

    private GameObject CreateLandingPad(Vector2 position, float radius)
    {
        return CreateCircleCollider(position, radius, landingPadLayer);
    }

    private GameObject CreateCircleCollider(Vector2 position, float radius, int layer)
    {
        GameObject landingPadObject = new GameObject("Test Landing Pad");
        landingPadObject.layer = layer;
        landingPadObject.transform.position = position;
        CircleCollider2D collider = landingPadObject.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = radius;
        landingPadObjects.Add(landingPadObject);
        Physics2D.SyncTransforms();
        return landingPadObject;
    }
}

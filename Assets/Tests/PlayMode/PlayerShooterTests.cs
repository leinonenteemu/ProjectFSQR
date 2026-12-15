using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

public sealed class PlayerShooterTests : InputTestFixture
{
    private GameObject _playerObject;
    private GameObject _cameraObject;
    private GameObject _projectilePrefabObject;
    private GameObject _landingPadObject;
    private InputActionAsset _actions;
    private PlayerInput _playerInput;
    private PlayerHealth _health;
    private PlayerController _controller;
    private Rigidbody2D _body;
    private PlayerMovementConfig _movementConfig;
    private Keyboard _keyboard;
    private int _landingPadLayer;

    [SetUp]
    public void SetUp()
    {
        _landingPadLayer = LayerMask.NameToLayer("LandingPad");
        Assert.That(_landingPadLayer, Is.GreaterThanOrEqualTo(0));
        _keyboard = InputSystem.AddDevice<Keyboard>();

        _actions = CreateInputActions();
        _cameraObject = new GameObject("Shooter Test Camera");
        Camera aimCamera = _cameraObject.AddComponent<Camera>();
        aimCamera.orthographic = true;
        aimCamera.orthographicSize = 5.625f;
        _cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        _projectilePrefabObject = new GameObject("Shooter Test Projectile");
        _projectilePrefabObject.AddComponent<Rigidbody2D>();
        _projectilePrefabObject.AddComponent<BoxCollider2D>().isTrigger = true;
        PlayerProjectile projectilePrefab = _projectilePrefabObject.AddComponent<PlayerProjectile>();

        _playerObject = new GameObject("Shooter Test Player");
        _playerObject.SetActive(false);
        _body = _playerObject.AddComponent<Rigidbody2D>();
        _playerObject.AddComponent<BoxCollider2D>();
        _health = _playerObject.AddComponent<PlayerHealth>();
        _playerInput = _playerObject.AddComponent<PlayerInput>();
        _playerInput.actions = _actions;
        _playerInput.defaultActionMap = "Player";
        _controller = _playerObject.AddComponent<PlayerController>();
        _movementConfig = ScriptableObject.CreateInstance<PlayerMovementConfig>();
        _controller.SetMovementConfig(_movementConfig);
        _controller.SetLandingPadLayerMask(1 << _landingPadLayer);
        _controller.SetGameplayCamera(aimCamera);
        _playerObject.AddComponent<PlayerInputModeController>();
        PlayerShooter shooter = _playerObject.AddComponent<PlayerShooter>();
        SetPrivateField(shooter, "_projectilePrefab", projectilePrefab);
        SetPrivateField(shooter, "_aimCamera", aimCamera);

        CreateLandingPad(Vector2.zero);
        _playerObject.SetActive(true);
        Physics2D.SyncTransforms();
        InputSystem.Update();
    }

    [TearDown]
    public override void TearDown()
    {
        if (_playerObject != null)
            Object.DestroyImmediate(_playerObject);
        if (_cameraObject != null)
            Object.DestroyImmediate(_cameraObject);
        if (_projectilePrefabObject != null)
            Object.DestroyImmediate(_projectilePrefabObject);
        if (_landingPadObject != null)
            Object.DestroyImmediate(_landingPadObject);
        if (_movementConfig != null)
            Object.DestroyImmediate(_movementConfig);
        if (_actions != null)
            Object.DestroyImmediate(_actions);

        foreach (PlayerProjectile projectile in Object.FindObjectsByType<PlayerProjectile>())
            Object.DestroyImmediate(projectile.gameObject);

        base.TearDown();
    }

    [UnityTest]
    public IEnumerator HeldFireStopsDuringFlightAndWhenPlayerActionMapSwitches()
    {
        Press(_keyboard.jKey);
        InputSystem.Update();
        Assert.That(CountProjectiles(), Is.EqualTo(2));

        _controller.ToggleFlight();
        yield return new WaitForSeconds(0.25f);
        Assert.That(CountProjectiles(), Is.EqualTo(2));

        _controller.ToggleFlight();
        yield return null;
        Assert.That(CountProjectiles(), Is.GreaterThanOrEqualTo(3));

        _health.Die();
        Assert.That(_playerInput.currentActionMap.name, Is.EqualTo("UI"));
        int projectileCountAfterDeath = CountProjectiles();
        yield return new WaitForSeconds(0.25f);
        Assert.That(CountProjectiles(), Is.EqualTo(projectileCountAfterDeath));
    }

    private void CreateLandingPad(Vector2 position)
    {
        _landingPadObject = new GameObject("Shooter Test Landing Pad");
        _landingPadObject.layer = _landingPadLayer;
        _landingPadObject.transform.position = position;
        CircleCollider2D collider = _landingPadObject.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 2f;
    }

    private int CountProjectiles()
    {
        return Object.FindObjectsByType<PlayerProjectile>().Length;
    }

    private static InputActionAsset CreateInputActions()
    {
        InputActionAsset actions = ScriptableObject.CreateInstance<InputActionAsset>();
        InputActionMap playerMap = actions.AddActionMap("Player");
        playerMap.AddAction("Shoot", InputActionType.Button, expectedControlLayout: "Button")
            .AddBinding("<Keyboard>/j");
        playerMap.AddAction("AimKeyboard", InputActionType.Value, expectedControlLayout: "Vector2");
        playerMap.AddAction("AimGamepad", InputActionType.Value, expectedControlLayout: "Vector2");
        playerMap.AddAction("AimPointer", InputActionType.Value, expectedControlLayout: "Vector2");

        actions.AddActionMap("UI").AddAction("Submit", InputActionType.Button, expectedControlLayout: "Button");
        return actions;
    }

    private static void SetPrivateField<T>(object target, string fieldName, T value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, "Expected serialized field was not found.");
        field.SetValue(target, value);
    }
}

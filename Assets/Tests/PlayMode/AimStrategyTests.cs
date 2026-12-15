using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class AimStrategyTests : InputTestFixture
{
    private InputActionAsset _actions;
    private InputActionMap _playerActionMap;
    private IAimStrategy[] _strategies;
    private IAimStrategy _activeStrategy;
    private Camera _aimCamera;

    [SetUp]
    public void SetUp()
    {
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
        InputSystem.AddDevice<Mouse>();

        _actions = ScriptableObject.CreateInstance<InputActionAsset>();
        _playerActionMap = _actions.AddActionMap("Player");

        InputAction keyboardAim = _playerActionMap.AddAction(
            "AimKeyboard",
            InputActionType.Value,
            expectedControlLayout: "Vector2");
        keyboardAim.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");

        _playerActionMap.AddAction(
                "AimGamepad",
                InputActionType.Value,
                expectedControlLayout: "Vector2")
            .AddBinding("<Gamepad>/rightStick");
        _playerActionMap.AddAction(
                "AimPointer",
                InputActionType.Value,
                expectedControlLayout: "Vector2")
            .AddBinding("<Mouse>/position");

        _aimCamera = new GameObject("Aim Test Camera").AddComponent<Camera>();
        _aimCamera.orthographic = true;
        _aimCamera.transform.position = new Vector3(0f, 0f, -10f);

        _strategies = new AimStrategyFactory().Create(_playerActionMap, _aimCamera);
        foreach (IAimStrategy strategy in _strategies)
        {
            strategy.BecameActive += HandleStrategyActivated;
            strategy.BecameUnavailable += HandleStrategyUnavailable;
            strategy.Enable();
        }

        _playerActionMap.Enable();
        InputSystem.Update();
        Assert.That(keyboard, Is.Not.Null);
        Assert.That(gamepad, Is.Not.Null);
    }

    [TearDown]
    public override void TearDown()
    {
        if (_strategies != null)
        {
            foreach (IAimStrategy strategy in _strategies)
            {
                strategy.BecameActive -= HandleStrategyActivated;
                strategy.BecameUnavailable -= HandleStrategyUnavailable;
                strategy.Disable();
            }
        }

        if (_playerActionMap != null)
            _playerActionMap.Disable();
        if (_aimCamera != null)
            Object.DestroyImmediate(_aimCamera.gameObject);
        if (_actions != null)
            Object.DestroyImmediate(_actions);

        base.TearDown();
    }

    [Test]
    public void ActiveStrategyChangesWhenPlayerMovesAimFromKeyboardToGamepad()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        Press(keyboard.upArrowKey);
        InputSystem.Update();
        Assert.That(_activeStrategy, Is.SameAs(_strategies[0]));

        Set(gamepad.rightStick, Vector2.right);
        InputSystem.Update();

        Assert.That(_activeStrategy, Is.SameAs(_strategies[1]));
        Assert.That(_activeStrategy.TryGetAimDirection(Vector2.zero, out Vector2 direction), Is.True);
        Assert.That(direction, Is.EqualTo(Vector2.right));
    }

    private void HandleStrategyActivated(IAimStrategy strategy)
    {
        _activeStrategy = strategy;
    }

    private void HandleStrategyUnavailable(IAimStrategy strategy)
    {
        if (_activeStrategy != strategy)
            return;

        _activeStrategy = null;
        foreach (IAimStrategy candidate in _strategies)
        {
            if (candidate.IsAvailable &&
                (_activeStrategy == null || candidate.Priority > _activeStrategy.Priority))
            {
                _activeStrategy = candidate;
            }
        }
    }
}

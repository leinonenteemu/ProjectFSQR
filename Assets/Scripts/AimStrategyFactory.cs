using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class AimStrategyFactory
{
    public IAimStrategy[] Create(InputActionMap actionMap, Camera aimCamera)
    {
        if (actionMap == null)
            throw new ArgumentNullException(nameof(actionMap));

        return new IAimStrategy[]
        {
            new KeyboardAimStrategy(FindRequiredAction(actionMap, "AimKeyboard")),
            new GamepadAimStrategy(FindRequiredAction(actionMap, "AimGamepad")),
            new MouseAimStrategy(FindRequiredAction(actionMap, "AimPointer"), aimCamera)
        };
    }

    private static InputAction FindRequiredAction(InputActionMap actionMap, string actionName)
    {
        InputAction action = actionMap.FindAction(actionName);
        if (action == null)
            throw new InvalidOperationException(
                $"Aim strategy requires the '{actionName}' action in the '{actionMap.name}' map.");

        return action;
    }
}

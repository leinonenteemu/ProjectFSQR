using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
public sealed class PlayerShooter : MonoBehaviour
{
    [SerializeField] private PlayerProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Camera aimCamera;
    [SerializeField, Min(0f)] private float projectileSpeed = 12f;
    [SerializeField, Min(0.01f)] private float shotsPerSecond = 5f;

    private Collider2D sourceCollider;
    private PlayerController playerController;
    private Vector2 lastAimDirection = Vector2.up;
    private float nextShotTime;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        sourceCollider = GetComponent<Collider2D>();
        if (aimCamera == null)
            aimCamera = Camera.main;
    }

    private void Update()
    {
        UpdateAimDirection();
        if (playerController.CanShoot && IsFirePressed() && Time.time >= nextShotTime)
        {
            Fire();
            nextShotTime = Time.time + 1f / shotsPerSecond;
        }
    }

    private void UpdateAimDirection()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            Vector2 keyboardAim = Vector2.zero;
            if (keyboard.leftArrowKey.isPressed) keyboardAim.x -= 1f;
            if (keyboard.rightArrowKey.isPressed) keyboardAim.x += 1f;
            if (keyboard.downArrowKey.isPressed) keyboardAim.y -= 1f;
            if (keyboard.upArrowKey.isPressed) keyboardAim.y += 1f;
            if (keyboardAim.sqrMagnitude > 0f)
            {
                lastAimDirection = keyboardAim.normalized;
                return;
            }
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stickAim = gamepad.rightStick.ReadValue();
            if (stickAim.sqrMagnitude > 0.04f)
            {
                lastAimDirection = stickAim.normalized;
                return;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && aimCamera != null)
        {
            Vector2 screenPosition = mouse.position.ReadValue();
            float cameraDistance = Mathf.Abs(aimCamera.transform.position.z - transform.position.z);
            Vector3 worldPosition = aimCamera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, cameraDistance));
            Vector2 pointerAim = (Vector2)worldPosition - (Vector2)transform.position;
            if (pointerAim.sqrMagnitude > 0.0001f)
                lastAimDirection = pointerAim.normalized;
        }
    }

    private bool IsFirePressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.jKey.isPressed)
            return true;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
            return true;

        Gamepad gamepad = Gamepad.current;
        return gamepad != null && gamepad.rightTrigger.isPressed;
    }

    private void Fire()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("PlayerShooter requires a projectile prefab.", this);
            enabled = false;
            return;
        }

        Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position;
        PlayerProjectile projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.Launch(lastAimDirection, projectileSpeed, sourceCollider);
    }
}

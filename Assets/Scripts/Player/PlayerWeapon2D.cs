using UnityEngine;

namespace ProjectFSQR.Player
{
    [RequireComponent(typeof(PlayerController2D))]
    public sealed class PlayerWeapon2D : MonoBehaviour
    {
        [SerializeField] private PlayerProjectile2D projectilePrefab;
        [SerializeField, Min(0f)] private float muzzleOffset = 0.4f;

        private PlayerController2D _playerController;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController2D>();
            if (projectilePrefab == null)
            {
                Debug.LogError("Assign a projectile prefab to PlayerWeapon2D.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.ShotRequested += Fire;
            }
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.ShotRequested -= Fire;
            }
        }

        private void Fire(Vector2 direction)
        {
            if (!_playerController.CanShoot || projectilePrefab == null)
            {
                return;
            }

            Vector3 offset = new Vector3(direction.x, direction.y, 0f) * muzzleOffset;
            Vector3 spawnPosition = transform.position + offset;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, direction);
            PlayerProjectile2D projectile = Instantiate(projectilePrefab, spawnPosition, rotation);
            projectile.Launch(direction);
        }

        private void OnValidate()
        {
            muzzleOffset = Mathf.Max(0f, muzzleOffset);
        }
    }
}

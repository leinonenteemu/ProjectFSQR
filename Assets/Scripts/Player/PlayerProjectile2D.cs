using UnityEngine;

namespace ProjectFSQR.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerProjectile2D : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 12f;
        [SerializeField, Min(0.01f)] private float lifetime = 2f;

        private Rigidbody2D _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.linearDamping = 0f;
        }

        public void Launch(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f)
            {
                Debug.LogError("PlayerProjectile2D requires a non-zero launch direction.", this);
                Destroy(gameObject);
                return;
            }

            _body.linearVelocity = direction.normalized * speed;
            Destroy(gameObject, lifetime);
        }

        private void OnValidate()
        {
            speed = Mathf.Max(0f, speed);
            lifetime = Mathf.Max(0.01f, lifetime);
        }
    }
}

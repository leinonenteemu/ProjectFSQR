using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerProjectile : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float lifetime = 3f;

    private Rigidbody2D body;
    private Collider2D projectileCollider;
    private Collider2D ownerCollider;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    public void Launch(Vector2 direction, float speed, Collider2D sourceCollider)
    {
        if (direction.sqrMagnitude <= 0f)
        {
            Debug.LogError("A projectile requires a non-zero launch direction.", this);
            Destroy(gameObject);
            return;
        }

        ownerCollider = sourceCollider;
        if (ownerCollider != null && projectileCollider != null)
            Physics2D.IgnoreCollision(projectileCollider, ownerCollider);

        body.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifetime);
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != ownerCollider)
            Destroy(gameObject);
    }
}

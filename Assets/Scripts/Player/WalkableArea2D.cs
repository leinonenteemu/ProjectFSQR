using UnityEngine;

namespace ProjectFSQR.Player
{
    public sealed class WalkableArea2D : MonoBehaviour
    {
        [SerializeField] private Collider2D areaCollider;

        private void Reset()
        {
            areaCollider = GetComponent<Collider2D>();
            if (areaCollider != null)
            {
                areaCollider.isTrigger = true;
            }
        }

        private void Awake()
        {
            if (areaCollider == null)
            {
                areaCollider = GetComponent<Collider2D>();
            }

            if (areaCollider == null || areaCollider is EdgeCollider2D)
            {
                Debug.LogError("WalkableArea2D requires a filled Collider2D shape.", this);
                enabled = false;
                return;
            }

            if (!areaCollider.isTrigger)
            {
                Debug.LogError("Walkable area colliders must be triggers so they do not block flight.", this);
                enabled = false;
            }
        }

        private void OnValidate()
        {
            if (areaCollider == null)
            {
                areaCollider = GetComponent<Collider2D>();
            }
        }

        public bool ContainsPoint(Vector2 point)
        {
            return isActiveAndEnabled &&
                   areaCollider != null &&
                   areaCollider.enabled &&
                   areaCollider.OverlapPoint(point);
        }
    }
}

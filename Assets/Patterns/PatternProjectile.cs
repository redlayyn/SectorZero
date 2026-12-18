using UnityEngine;

namespace SectorZero.Patterns
{
    public class PatternProjectile : MonoBehaviour
    {
        private Vector2 moveDirection = Vector2.right;
        private float moveSpeed = 10f;
        private float lifeTime = 2.5f;

        public void Initialize(Vector2 direction, float speed, Color color)
        {
            moveDirection = direction.normalized;
            moveSpeed = speed;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = color;
            }
        }

        private void Update()
        {
            transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
            lifeTime -= Time.deltaTime;
            if (lifeTime <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}

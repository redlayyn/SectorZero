using UnityEngine;

namespace SectorZero.Patterns
{
    public class EnemySpammer : EnemyBehaviorBase
    {
        [SerializeField] private float attackInterval = 1.1f;
        private float timer;

        protected override void OnSpawn()
        {
            timer = 0.2f;
        }

        protected override bool ShouldAttack()
        {
            timer -= Time.deltaTime;
            return timer <= 0f;
        }

        protected override void HandleAttackLogic()
        {
            timer = attackInterval;
            PlayAttackAnimation();

            if (projectilePrefab != null && firePoint != null)
            {
                GameObject proj = Object.Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                PatternProjectile p = proj.GetComponent<PatternProjectile>();
                if (p != null)
                {
                    p.Initialize(Vector2.left, 8f, new Color(1f, 0.2f, 0.4f));
                }
            }
        }
    }
}

using UnityEngine;

namespace SectorZero.Patterns
{
    public class SpreadShotStrategy : IAttackStrategy
    {
        public string AttackName => "Веерный залп";

        public void Attack(Animator animator, Transform firePoint, GameObject projectilePrefab)
        {
            if (animator != null)
            {
                animator.SetTrigger("Attack2");
            }

            if (projectilePrefab != null && firePoint != null)
            {
                float[] angles = { -15f, 0f, 15f };
                foreach (float angle in angles)
                {
                    Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                    Vector2 dir = rot * Vector2.right;
                    GameObject proj = Object.Instantiate(projectilePrefab, firePoint.position, rot);
                    PatternProjectile p = proj.GetComponent<PatternProjectile>();
                    if (p != null)
                    {
                        p.Initialize(dir, 9f, Color.yellow);
                    }
                }
            }
        }
    }
}

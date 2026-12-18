using UnityEngine;

namespace SectorZero.Patterns
{
    public class SingleShotStrategy : IAttackStrategy
    {
        public string AttackName => "Одиночный выстрел";

        public void Attack(Animator animator, Transform firePoint, GameObject projectilePrefab)
        {
            if (animator != null)
            {
                animator.SetTrigger("Attack1");
            }

            if (projectilePrefab != null && firePoint != null)
            {
                GameObject proj = Object.Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                PatternProjectile p = proj.GetComponent<PatternProjectile>();
                if (p != null)
                {
                    p.Initialize(Vector2.right, 10f, Color.cyan);
                }
            }
        }
    }
}

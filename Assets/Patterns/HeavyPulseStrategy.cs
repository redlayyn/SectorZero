using UnityEngine;

namespace SectorZero.Patterns
{
    public class HeavyPulseStrategy : IAttackStrategy
    {
        public string AttackName => "Мощный импульс";

        public void Attack(Animator animator, Transform firePoint, GameObject projectilePrefab)
        {
            if (animator != null)
            {
                animator.SetTrigger("Attack3");
            }

            if (projectilePrefab != null && firePoint != null)
            {
                GameObject proj = Object.Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                proj.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
                PatternProjectile p = proj.GetComponent<PatternProjectile>();
                if (p != null)
                {
                    p.Initialize(Vector2.right, 14f, new Color(1f, 0.35f, 0.2f));
                }
            }
        }
    }
}

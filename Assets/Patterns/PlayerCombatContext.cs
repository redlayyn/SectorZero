using UnityEngine;

namespace SectorZero.Patterns
{
    public class PlayerCombatContext : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform firePoint;
        [SerializeField] private GameObject projectilePrefab;

        private IAttackStrategy currentStrategy;

        public void Init(Animator anim, Transform point, GameObject prefab)
        {
            animator = anim;
            firePoint = point;
            projectilePrefab = prefab;
        }

        public void SetStrategy(IAttackStrategy strategy)
        {
            currentStrategy = strategy;
        }

        public void PerformAttack()
        {
            if (currentStrategy == null) return;
            currentStrategy.Attack(animator, firePoint, projectilePrefab);
        }
    }
}

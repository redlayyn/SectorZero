using UnityEngine;

namespace SectorZero.Patterns
{
    public abstract class EnemyBehaviorBase : MonoBehaviour
    {
        [SerializeField] protected Animator animator;
        [SerializeField] protected Transform firePoint;
        [SerializeField] protected GameObject projectilePrefab;

        public void Init(Animator anim, Transform point, GameObject prefab)
        {
            animator = anim;
            firePoint = point;
            projectilePrefab = prefab;
        }

        public void ActivateEnemy()
        {
            gameObject.SetActive(true);
            OnSpawn();
        }

        public void DeactivateEnemy()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            ExecuteTemplateBehavior();
        }

        public void ExecuteTemplateBehavior()
        {
            if (ShouldAttack())
            {
                HandleAttackLogic();
            }
            else
            {
                HandleIdleLogic();
            }
        }

        protected virtual void OnSpawn() { }
        protected abstract bool ShouldAttack();
        protected abstract void HandleAttackLogic();
        protected virtual void HandleIdleLogic() { }

        public virtual void OnPlayerAttackedSync() { }

        protected void PlayAttackAnimation()
        {
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }
        }
    }
}

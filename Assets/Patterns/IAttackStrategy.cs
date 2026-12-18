using UnityEngine;

namespace SectorZero.Patterns
{
    public interface IAttackStrategy
    {
        string AttackName { get; }
        void Attack(Animator animator, Transform firePoint, GameObject projectilePrefab);
    }
}

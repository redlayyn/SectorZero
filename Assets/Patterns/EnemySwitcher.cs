using UnityEngine;

namespace SectorZero.Patterns
{
    public class EnemySwitcher : MonoBehaviour
    {
        [SerializeField] private EnemyBehaviorBase[] enemyPool;
        private int currentEnemyIndex = 0;

        public void Init(EnemyBehaviorBase[] enemies)
        {
            enemyPool = enemies;
            currentEnemyIndex = 0;

            for (int i = 0; i < enemyPool.Length; i++)
            {
                if (enemyPool[i] != null)
                {
                    if (i == currentEnemyIndex)
                        enemyPool[i].ActivateEnemy();
                    else
                        enemyPool[i].DeactivateEnemy();
                }
            }
        }

        public void SwitchToNextEnemy()
        {
            if (enemyPool == null || enemyPool.Length == 0) return;

            if (enemyPool[currentEnemyIndex] != null)
            {
                enemyPool[currentEnemyIndex].DeactivateEnemy();
            }

            currentEnemyIndex = (currentEnemyIndex + 1) % enemyPool.Length;

            if (enemyPool[currentEnemyIndex] != null)
            {
                enemyPool[currentEnemyIndex].ActivateEnemy();
            }
        }

        public void NotifyPlayerAttacked()
        {
            if (enemyPool == null || enemyPool.Length == 0) return;

            if (enemyPool[currentEnemyIndex] != null)
            {
                enemyPool[currentEnemyIndex].OnPlayerAttackedSync();
            }
        }
    }
}

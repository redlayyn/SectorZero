using UnityEngine;
using UnityEngine.UI;

namespace SectorZero.Patterns
{
    public class PatternsBootstrapper : MonoBehaviour
    {
        [SerializeField] private PlayerCombatContext playerContext;
        [SerializeField] private AttackPerformer attackPerformer;
        [SerializeField] private EnemySwitcher enemySwitcher;
        [SerializeField] private Button[] strategyButtons;
        [SerializeField] private EnemyBehaviorBase[] enemies;

        private void Awake()
        {
            if (attackPerformer != null && playerContext != null && strategyButtons != null)
            {
                attackPerformer.Init(playerContext, strategyButtons);
            }

            if (enemySwitcher != null && enemies != null)
            {
                enemySwitcher.Init(enemies);
            }

            if (attackPerformer != null && enemySwitcher != null)
            {
                attackPerformer.OnStrategySwitched += enemySwitcher.SwitchToNextEnemy;
                attackPerformer.OnPlayerAttacked += enemySwitcher.NotifyPlayerAttacked;
            }
        }

        private void OnDestroy()
        {
            if (attackPerformer != null && enemySwitcher != null)
            {
                attackPerformer.OnStrategySwitched -= enemySwitcher.SwitchToNextEnemy;
                attackPerformer.OnPlayerAttacked -= enemySwitcher.NotifyPlayerAttacked;
            }
        }
    }
}

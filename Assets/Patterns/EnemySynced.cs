namespace SectorZero.Patterns
{
    public class EnemySynced : EnemyBehaviorBase
    {
        private bool syncAttackRequested;

        protected override void OnSpawn()
        {
            syncAttackRequested = false;
        }

        public override void OnPlayerAttackedSync()
        {
            syncAttackRequested = true;
        }

        protected override bool ShouldAttack()
        {
            return syncAttackRequested;
        }

        protected override void HandleAttackLogic()
        {
            syncAttackRequested = false;
            PlayAttackAnimation();
        }

        protected override void HandleIdleLogic()
        {
        }
    }
}

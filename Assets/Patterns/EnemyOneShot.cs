namespace SectorZero.Patterns
{
    public class EnemyOneShot : EnemyBehaviorBase
    {
        private bool hasAttackedOnSpawn;

        protected override void OnSpawn()
        {
            hasAttackedOnSpawn = false;
        }

        protected override bool ShouldAttack()
        {
            return !hasAttackedOnSpawn;
        }

        protected override void HandleAttackLogic()
        {
            PlayAttackAnimation();
            hasAttackedOnSpawn = true;
        }

        protected override void HandleIdleLogic()
        {
        }
    }
}

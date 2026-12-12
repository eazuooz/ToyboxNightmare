using GameFramework.Fsm;

namespace ToyBoxNightmare
{
    /// <summary>플레이어(또는 아군 미끼)를 쫓으며 사거리 안에서 공격하는 상태.</summary>
    public sealed class EnemyChaseState : EnemyStateBase
    {
        protected override void OnStateUpdate(IFsm<EnemyLogic> fsm, EnemyLogic owner, float elapseSeconds)
        {
            if (TryChangeToDying(fsm, owner))
            {
                return;
            }

            PlayerLogic player = EntityFinder.FindPlayerOrNull();

            bool bPlayerSpawned = player != null && player.IsAvailable;
            if (!bPlayerSpawned)
            {
                owner.StopMoving();
                ChangeState<EnemyIdleState>(fsm);
                return;
            }

            if (player.IsDead)
            {
                owner.StopMoving();
                owner.NotifyPlayerDead();
                ChangeState<EnemyIdleState>(fsm);
                return;
            }

            owner.TickChase(player, elapseSeconds);
            owner.TickAttack(player, elapseSeconds);
        }
    }
}

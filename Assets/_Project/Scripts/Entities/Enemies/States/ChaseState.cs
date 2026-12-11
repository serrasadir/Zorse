using UnityEngine;
using BlobSurvivor.Data;

namespace BlobSurvivor.Entities.Enemies
{
    public class ChaseState : IEnemyState
    {
        public void Enter(EnemyBase enemy) { }

        public void Update(EnemyBase enemy, bool aiTick)
        {
            if (enemy.BlobTransform == null || enemy.Data == null) return;

            // NavMesh pathfinding pahalı — her frame değil, throttle tick'te yeniden hedeflenir
            if (aiTick)
                enemy.SetDestination(enemy.BlobTransform.position);

            float sqrDist = enemy.FlatSqrDistanceToBlob();
            float attackRange = enemy.EffectiveAttackRange();

            // Motorlu polis: menzildeyse ve görüş açıksa dalışa geçer.
            float dashRange = enemy.Data.DashRange;
            if (aiTick && dashRange > 0f && Time.time >= enemy.NextDashTime && !enemy.IsStunned
                && sqrDist <= dashRange * dashRange && sqrDist > attackRange * attackRange && enemy.HasLineOfSightToBlob())
            {
                enemy.ChangeState(enemy.Dash);
                return;
            }
            if (sqrDist <= attackRange * attackRange)
            {
                // Menzilli düşman, arada bina varsa ateş etmek yerine yürümeye devam eder.
                if (enemy.Data.AttackType != EnemyAttackType.Ranged)
                    enemy.ChangeState(enemy.Attack);
                else if (aiTick && enemy.HasLineOfSightToBlob())
                    enemy.ChangeState(enemy.RangedAttack);
            }
            else if (!enemy.CanSeeBlob())
                enemy.ChangeState(enemy.Patrol);
        }

        public void Exit(EnemyBase enemy) { }
    }
}

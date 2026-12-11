using UnityEngine;

namespace BlobSurvivor.Entities.Enemies
{
    public class AttackState : IEnemyState
    {
        private int _burstHitsRemaining;
        private float _burstTimer;

        public void Enter(EnemyBase enemy)
        {
            enemy.StopMoving();
            _burstHitsRemaining = 0;
        }

        public void Update(EnemyBase enemy, bool aiTick)
        {
            if (enemy.BlobTransform == null || enemy.Data == null) return;

            // StopMoving dönüşü de keser: temas halinde blob'a dönsün. Kalkanlı (dönüş tavanı olan)
            // saldırırken dönmez: arkadan dolaşılabilmesi tasarım gereği.
            if (enemy.Data.MaxTurnSpeed <= 0f) enemy.FaceTowards(enemy.DirectionToBlob());

            if (_burstHitsRemaining > 0)
                UpdateBurst(enemy);
            else
                UpdateCooldown(enemy);

            float sqrDist = enemy.FlatSqrDistanceToBlob();
            float leaveRange = enemy.EffectiveAttackRange() * 1.2f;
            if (sqrDist > leaveRange * leaveRange)
                enemy.ChangeState(enemy.Chase);
        }

        private void UpdateCooldown(EnemyBase enemy)
        {
            // İlk temasta bekleme yok; sonraki vuruşlar AttackCooldown aralıkla.
            if (Time.time >= enemy.NextMeleeAttackTime)
            {
                enemy.NextMeleeAttackTime = Time.time + enemy.Data.AttackCooldown;
                // Elit düşman: 3'lü seri vuruş (GDD 5.1). Normal düşman: tek vuruş.
                if (enemy.Data.IsElite && enemy.Data.AttackHitCount > 1)
                {
                    _burstHitsRemaining = enemy.Data.AttackHitCount;
                    _burstTimer = 0f;
                }
                else
                {
                    enemy.PerformAttack();
                }
            }
        }

        private void UpdateBurst(EnemyBase enemy)
        {
            _burstTimer -= Time.deltaTime;
            if (_burstTimer <= 0f)
            {
                enemy.PerformAttack();
                _burstHitsRemaining--;
                _burstTimer = enemy.Data.AttackHitInterval;
            }
        }

        public void Exit(EnemyBase enemy) { }
    }
}

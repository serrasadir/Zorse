using UnityEngine;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Entities.Enemies;
using BlobSurvivor.Systems;

namespace BlobSurvivor.Entities.Blob
{
    public class BlobConsumption : MonoBehaviour
    {
        private BlobGrowth _blobGrowth;
        private BlobHealth _blobHealth;
        private ScoreSystem _scoreSystem;
        private EatEffects _eatEffects;

        private void Awake()
        {
            _blobGrowth = GetComponent<BlobGrowth>();
            _blobHealth = GetComponent<BlobHealth>();
            // 2026-09-06 (Serra): oyunun en sık çalışan yolu (her yeme) `FindAnyObjectByType` çağırıyordu —
            // Awake'te bir kere cache'lendi (CLAUDE.md'nin kendi kuralına aykırıydı, Temmuz 2026'daki bir
            // kod incelemesinde de flag'lenip hiç düzeltilmemişti).
            _scoreSystem = FindAnyObjectByType<ScoreSystem>();
            _eatEffects = GetComponent<EatEffects>();
            if (_eatEffects == null) _eatEffects = gameObject.AddComponent<EatEffects>();
            foreach (SphereCollider c in GetComponents<SphereCollider>())
                if (c.isTrigger) { _mouth = c; _mouthBaseRadius = c.radius; break; }
        }

        // Market güçlendiricileri (GameManager run başında yazar).
        public float BiteResist { get; set; } // Kalın Deri: polis ısırığı bu oranda azalır
        private SphereCollider _mouth;        // yeme tetikleyicisi
        private float _mouthBaseRadius;

        // Geniş Ağız: yeme tetikleyicisinin yarıçapı (gövde ölçeğiyle birlikte büyür).
        public void SetMouthScale(float scale)
        {
            if (_mouth != null) _mouth.radius = _mouthBaseRadius * Mathf.Max(1f, scale);
        }

        // Önle yeme: blob'un arkasındaki RearAngle'lık dilim (popo) yemez; arkadan değen obje içinden geçer,
        // yüz ona dönünce (OnTriggerStay) yenir. Vakumla çekilenler ve Kara Delik kural dışı.
        private const float RearAngle = 120f;
        private static readonly float MinFrontDot = Mathf.Cos((180f - RearAngle * 0.5f) * Mathf.Deg2Rad);

        private struct Contact { public IConsumable Consumable; public GameObject Owner; public EnemyBase Enemy; }
        private readonly System.Collections.Generic.Dictionary<Collider, Contact> _contacts =
            new System.Collections.Generic.Dictionary<Collider, Contact>();
        private BlobVisual _visual;
        private VacuumComponent _vacuum;

        private Contact Lookup(Collider other)
        {
            if (!_contacts.TryGetValue(other, out Contact c))
            {
                c = new Contact { Consumable = other.GetComponent<IConsumable>(), Owner = other.gameObject, Enemy = other.GetComponent<EnemyBase>() };
                // Şehir eşyasının yeme alanı (child tetikleyici): sahibi yenir.
                if (c.Consumable == null && other.isTrigger && other.name == CityConsumable.EatZoneName && other.transform.parent != null)
                {
                    CityConsumable owner = other.transform.parent.GetComponent<CityConsumable>();
                    if (owner != null) { c.Consumable = owner; c.Owner = owner.gameObject; }
                }
                _contacts[other] = c;
            }
            return c;
        }

        // Temas noktası blob'un önünde mi? Görünümü olmayan (yüzsüz küre) blob her yönden yer.
        public bool CanEatFrom(Vector3 point)
        {
            if (_visual == null) _visual = GetComponent<BlobVisual>();
            if (_visual == null || !_visual.HasFacing) return true;
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return true; // obje merkeze girmiş
            return Vector3.Dot(_visual.Forward, dir.normalized) >= MinFrontDot;
        }

        private bool CanEat(Collider other, IConsumable consumable)
        {
            if (CanEatFrom(other.ClosestPoint(transform.position))) return true;
            if (consumable == null || !consumable.IsVacuumable) return false;
            if (_vacuum == null) _vacuum = GetComponent<VacuumComponent>();
            return _vacuum != null && _vacuum.Reach > 0f;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Blob'un iki collider'ı (trigger + solid) aynı adımda iki çağrı üretebilir; ilki nesneyi zaten yedi.
            if (!other.gameObject.activeInHierarchy) return;

            Contact c = Lookup(other);
            if (c.Consumable != null && c.Consumable.RequiredTier > _blobGrowth.CurrentTier)
            {
                if (c.Consumable.Data.IsHazard) _blobHealth.TakeDamage(c.Consumable.Data.HazardAmount);
                return;
            }
            TryEat(other, c);
        }

        // Arkadan değip yenmeyen obje: yüz ona dönünce yenir. Sadece temas süren birkaç obje için çalışır.
        private void OnTriggerStay(Collider other)
        {
            if (!other.gameObject.activeInHierarchy) return;
            Contact c = Lookup(other);
            if (c.Consumable != null && c.Consumable.RequiredTier > _blobGrowth.CurrentTier) return;
            TryEat(other, c);
        }

        private void TryEat(Collider other, Contact c)
        {
            if (c.Consumable != null)
            {
                if (CanEat(other, c.Consumable)) Consume(c.Consumable, c.Owner);
                return;
            }

            // Karar 5 (yeme birincil): sürü Tier3+, elit Tier5'te temasla yutulabilir (A12 API'si).
            EnemyBase enemy = c.Enemy;
            if (enemy == null) return;

            BlobTier effectiveTier = _blobGrowth.CurrentTier;

            if (!enemy.CanBeConsumedBy(effectiveTier)) return;
            if (!enemy.IsBoss && !CanEat(other, null)) return;

            // TryConsumeByBlob düşmanı havuza döndürür; hasar ondan önce okunur.
            float biteDamage = enemy.GetConsumeDamage(effectiveTier);
            BlobTier foodTier = enemy.Data != null ? enemy.Data.RequiredConsumeTier : effectiveTier;
            if (enemy.TryConsumeByBlob(effectiveTier, out float massReward))
            {
                _blobGrowth.AddMass(massReward * SkillMass(EatKind.Enemy, foodTier));
                Skills?.OnAte(EatKind.Enemy, foodTier);
                Core.GameEvents.RaiseBlobAte(foodTier);
                _blobGrowth.PunchScale();
                if (Skills != null && Skills.NoBiteDamage) biteDamage = 0f; // Yara Öfkesi Sv.5
                biteDamage *= 1f - Mathf.Clamp01(BiteResist);
                if (biteDamage > 0f)
                {
                    // Isırık: hasar (kırmızı parlama + kamera sarsıntısı OnDamaged'dan) + belirgin titreşim.
                    _blobHealth.TakeDamage(biteDamage);
                    Core.Haptics.Impact(1);
                }
            }
        }

        // B17 evrimi "Kara Delik" (BlackHoleComponent) temassız otomatik yutma için bu girişi kullanır —
        // normal temas akışıyla (Consume) aynı sonucu üretir, tek fark tetikleyicinin OverlapSphere olması.
        public void ConsumeDirect(IConsumable consumable, GameObject obj) => Consume(consumable, obj);

        // Dönme dolap gibi temassız yutma: düşman yutulmuş sayılır (kütle, skill kancası, yeme görevi), ısırık yok.
        public bool ConsumeEnemyDirect(EnemyBase enemy, BlobTier tier)
        {
            if (_blobGrowth == null || enemy == null) return false;
            BlobTier foodTier = enemy.Data != null ? enemy.Data.RequiredConsumeTier : tier;
            if (!enemy.TryConsumeByBlob(tier, out float massReward)) return false;
            AddEnemyMass(massReward, foodTier);
            _blobGrowth.PunchScale();
            return true;
        }

        // Yutulan düşmanın kütlesi + skill kancası + yeme görevi (şişmeyi çağıran yapar: Lamba Direği savuruşta bir kez).
        public void AddEnemyMass(float massReward, BlobTier foodTier)
        {
            if (_blobGrowth == null) return;
            _blobGrowth.AddMass(massReward * SkillMass(EatKind.Enemy, foodTier));
            Skills?.OnAte(EatKind.Enemy, foodTier);
            Core.GameEvents.RaiseBlobAte(foodTier);
        }

        public void Punch() => _blobGrowth?.PunchScale();

        // Hareketli araba (CarController kendi havuzuna döner).
        public void ConsumeVehicle(float mass, int score, BlobTier tier, Bounds bounds, Color crumbA, Color crumbB)
        {
            if (_blobGrowth == null) return;
            _blobGrowth.AddMass(mass * SkillMass(EatKind.Vehicle, tier));
            Skills?.OnAte(EatKind.Vehicle, tier);
            Core.GameEvents.RaiseBlobAte(tier);
            Core.GameEvents.RaiseVehicleEaten();
            _blobGrowth.PunchScale(tier);
            _scoreSystem?.AddScore(score);
            _eatEffects.Play(tier, bounds, crumbA, crumbB);
        }

        // Skill kancaları (BlobSkills kendini burada kaydeder; skill yoksa null).
        public BlobSkills Skills { get; set; }

        private float SkillMass(EatKind kind, BlobTier tier) => Skills != null ? Skills.MassMultiplier(kind, tier) : 1f;

        private void Consume(IConsumable consumable, GameObject obj)
        {
            if (_blobGrowth == null) return;
            bool pedestrian = consumable is Pedestrians.PedestrianController;
            EatKind kind = pedestrian ? EatKind.Pedestrian : EatKind.Object;
            _blobGrowth.AddMass(consumable.MassValue * SkillMass(kind, consumable.RequiredTier));
            Skills?.OnAte(kind, consumable.RequiredTier);
            Core.GameEvents.RaiseBlobAte(consumable.RequiredTier);
            if (pedestrian) Core.GameEvents.RaisePedestrianEaten();
            else if (consumable.RequiredTier >= BlobTier.Large) Core.GameEvents.RaiseBigObjectEaten(obj.name, consumable.RequiredTier);
            _blobGrowth.PunchScale(consumable.RequiredTier);

            _scoreSystem?.AddScore(consumable.Data.ScoreValue);

            // Efekt obje kapanmadan önce: pasif renderer'ın bounds'u boş gelir. Medium altı sadece titreşim.
            ConsumableData data = consumable.Data;
            Renderer renderer = consumable.RequiredTier >= BlobTier.Medium ? obj.GetComponentInChildren<Renderer>() : null;
            if (renderer != null && data != null)
                _eatEffects.Play(consumable.RequiredTier, renderer.bounds, data.CrumbColorA, data.CrumbColorB);
            else
                Haptics.LightTap(); // 2026-11-02: Handheld.Vibrate() bildirim gibi güçlüydü

            // Görsel kopya blob'a çekilir (obje aşağıda hemen kaybolur); büyük şehir objelerinde kırıntı yeter.
            SlurpFx.Play(obj, transform, consumable.RequiredTier < BlobTier.Medium);
            consumable.OnConsumed();
            if (obj.name.StartsWith(FerrisWheelForm.SourceName)) FerrisWheelForm.Begin(gameObject); // özel dönüşüm
            else if (obj.name.StartsWith(FerrisWheelForm.WindmillSource)) FerrisWheelForm.Begin(gameObject, windmill: true);

            // B14: pool'a gerçek dönüş — önceden sadece SetActive(false) yapılıyordu, pool Queue'su
            // hiç dolmuyordu.
            // M24: ReturnToOwner() virtual olduğu için burada spawner tipine bakmaya gerek yok —
            // PedestrianController kendi PedestrianSpawner'ına döner.
            ConsumableBase pooled = obj.GetComponent<ConsumableBase>();
            if (pooled != null)
                pooled.ReturnToOwner();
            else
                obj.SetActive(false);
        }
    }
}

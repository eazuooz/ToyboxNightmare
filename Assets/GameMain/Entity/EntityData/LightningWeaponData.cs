using GameFramework;

namespace ToyBoxNightmare
{
    /// <summary>번개(<see cref="LightningWeaponLogic"/>)의 능력치. 값은 <see cref="WeaponTable"/> 에서 온다.</summary>
    public class LightningWeaponData : WeaponData
    {
        public static LightningWeaponData Create(int entityID, int typeID, int ownerID, int slot)
        {
            LightningWeaponData data = ReferencePool.Acquire<LightningWeaponData>();
            data.FillWeapon(entityID, typeID, ownerID, slot, WeaponTable.LIGHTNING_COOLDOWN);

            data.Range             = WeaponTable.LIGHTNING_RANGE;
            data.Damage            = WeaponTable.LIGHTNING_DAMAGE;
            data.HitEffectAsset    = WeaponTable.LIGHTNING_HIT_ASSET;
            data.HitEffectLifetime = WeaponTable.LIGHTNING_HIT_LIFETIME;

            return data;
        }

        /// <summary>광선이 닿는 최대 거리.</summary>
        public float Range { get; private set; }

        /// <summary>한 발의 피해.</summary>
        public int Damage { get; private set; }

        /// <summary>맞은 자리에 띄울 이펙트의 Addressables 주소와 수명.</summary>
        public string HitEffectAsset { get; private set; }
        public float HitEffectLifetime { get; private set; }

        public override void Clear()
        {
            base.Clear();

            Range             = 0f;
            Damage            = 0;
            HitEffectAsset    = null;
            HitEffectLifetime = 0f;
        }
    }
}

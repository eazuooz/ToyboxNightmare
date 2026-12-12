namespace ToyBoxNightmare
{
    /// <summary>
    /// 사운드 그룹 이름과 Addressables 주소를 모아 둔다.
    ///
    /// <b>그룹 이름은 AudioMixer 의 그룹 이름과 정확히 같아야 한다.</b>
    /// <c>SoundComponent.AddSoundGroup</c> 이 <c>Master/{그룹이름}</c> 으로 믹서 그룹을 찾고,
    /// 못 찾으면 조용히 Master 로 떨어진다 — 그러면 M8 의 볼륨 슬라이더가 안 먹는다.
    /// MasterMixer 의 그룹은 Master / Music / Soundeffects 다.
    /// </summary>
    public static class SoundTable
    {
        // ─── 사운드 그룹 ───

        /// <summary>배경음악. 동시에 한 곡만 나오면 되므로 에이전트 1개.</summary>
        public const string MUSIC_GROUP = "Music";

        /// <summary>효과음. 피격·사망이 겹치므로 에이전트를 여러 개 둔다.</summary>
        public const string SFX_GROUP = "Soundeffects";

        // ─── Addressables 주소 ───

        public const string BACKGROUND_MUSIC = "BackgroundMusic";

        // 무기·디버프. 주소가 엔티티 프리팹의 주소(LightningHit, StinkHit …)와 겹치지 않게 Sound 를 붙였다 —
        // Addressables 주소는 에셋 종류와 무관하게 하나의 이름공간이다.
        public const string LIGHTNING_FIRE  = "LightningFireSound";
        public const string LIGHTNING_HIT   = "LightningHitSound";
        public const string FROST_CONE_LOOP  = "FrostConeLoopSound";
        public const string STINK_FIRE      = "StinkFireSound";
        public const string STINK_HIT       = "StinkHitSound";
        public const string SLIME_HIT       = "SlimeHitSound";
        public const string ENEMY_FREEZE    = "EnemyFreezeSound";
        public const string ENEMY_SLIME_LOOP = "EnemySlimeLoopSound";

        public const string PLAYER_HURT  = "PlayerHurt";
        public const string PLAYER_DEATH = "PlayerDeath";

        // 적 종별 클립. 원본에 클립이 있는 종은 셋뿐이라(ZomBunny / ZomBear / Hellephant)
        // 나머지 둘은 체급이 비슷한 쪽을 빌려 쓴다. 전용 클립이 생기면 여기만 고치면 된다.
        private const string ZOM_BUNNY_HURT   = "ZomBunnyHurt";
        private const string ZOM_BUNNY_DEATH  = "ZomBunnyDeath";
        private const string ZOM_BEAR_HURT    = "ZomBearHurt";
        private const string ZOM_BEAR_DEATH   = "ZomBearDeath";
        private const string HELLEPHANT_HURT  = "HellephantHurt";
        private const string HELLEPHANT_DEATH = "HellephantDeath";

        /// <summary>적 종의 Addressables 주소로 피격음 주소를 얻는다. 모르는 종이면 null.</summary>
        public static string GetEnemyHurtSoundOrNull(string enemyAssetName)
        {
            switch (enemyAssetName)
            {
                case "Zombunny":   return ZOM_BUNNY_HURT;
                case "ZombieDuck": return ZOM_BUNNY_HURT;   // 대역 — 전용 클립 없음
                case "ZomBear":    return ZOM_BEAR_HURT;
                case "Clown":      return ZOM_BEAR_HURT;    // 대역 — 전용 클립 없음
                case "Hellephant": return HELLEPHANT_HURT;
                default:           return null;
            }
        }

        /// <summary>적 종의 Addressables 주소로 사망음 주소를 얻는다. 모르는 종이면 null.</summary>
        public static string GetEnemyDeathSoundOrNull(string enemyAssetName)
        {
            switch (enemyAssetName)
            {
                case "Zombunny":   return ZOM_BUNNY_DEATH;
                case "ZombieDuck": return ZOM_BUNNY_DEATH;  // 대역
                case "ZomBear":    return ZOM_BEAR_DEATH;
                case "Clown":      return ZOM_BEAR_DEATH;   // 대역
                case "Hellephant": return HELLEPHANT_DEATH;
                default:           return null;
            }
        }
    }
}

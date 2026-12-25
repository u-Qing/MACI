namespace CyberInvasion
{
    /// <summary>音效編號（FR-7.2）。順序對應 AudioManager 的 sfxClips，新的音效加在最後。</summary>
    public enum Sfx
    {
        Shoot,
        Hit,
        PlayerHurt,
        Dodge,
        EnemyDie,
        PartBreak,
        BossDie,
        Pickup,
        Shockwave,
        Shield,
        Overload,
        SkillUnlock,
        Click,
        Hover,
        Gate,
        Victory,
        Defeat,
        Warning,
        Heal,
        Achievement,
        LowHp,

        // 以下由 AudioManager 從 Resources/Sfx 讀取；沒有音檔時用原本的音效代替
        Blackout,
        PowerOn,
        Buy,
        Equip,
        PerfectDodge,
        PerkOpen,
        PerkPick,
        Guardian,
        RouteOpen,
        Portal,
        Streak,
        Mission,
        Record,

        // 怪物、Boss 與場景
        EnemyShoot,
        SniperShoot,
        EnemyCharge,
        EnemyDash,
        BeamCharge,
        BeamFire,
        BindHit,
        TrapPlace,
        TrapHit,
        FieldPlace,
        Stealth,
        Decoy,
        Split,
        Blink,
        Escalate,
        Fuse,
        Explode,
        ShieldHit,
        ShieldUp,
        ShieldBreak,
        Jam,
        BossCharge,
        BossShoot,
        BossBurst,
        BossPhase,
        Summon,
        Car,
        Denied,
        Step,
        GateClose,
        GateOpen,
        BossSpread,
        BossSpiral,
        BombTick
    }

    /// <summary>背景音樂編號（FR-7.1）。順序對應 AudioManager 的 musicClips。</summary>
    public enum MusicTrack
    {
        Menu,
        Battle,
        Boss,
        BossPhase2
    }
}

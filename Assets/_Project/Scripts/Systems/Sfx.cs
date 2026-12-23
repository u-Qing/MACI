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
        LowHp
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

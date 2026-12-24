using System;

namespace CyberInvasion
{
    public enum PerkKind
    {
        Attack,
        Survival,
        Technique,
        Skill,
        Reward
    }

    /// <summary>三選一強化的一個選項（FR-10.2）。效果只改 RunModifiers，或立刻回復 HP。</summary>
    public sealed class Perk
    {
        public readonly string Id;
        public readonly string Name;
        public readonly PerkKind Kind;
        public readonly string Text;

        /// <summary>代價；沒有代價時為空字串。</summary>
        public readonly string Cost;

        /// <summary>Resources/SkillIcons 底下的檔名。</summary>
        public readonly string Icon;

        /// <summary>立刻回復的 HP。</summary>
        public readonly int Heal;

        private readonly Action<RunModifiers> _apply;

        public Perk(string id, string name, PerkKind kind, string text, string cost, string icon, int heal, Action<RunModifiers> apply)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Text = text;
            Cost = cost;
            Icon = icon;
            Heal = heal;
            _apply = apply;
        }

        public void Apply(RunModifiers modifiers)
        {
            if (_apply != null)
            {
                _apply(modifiers);
            }
        }
    }
}

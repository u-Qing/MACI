using System;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>每隻 Boss 的專屬普攻與技能（claude/Boss技能設計.md §2）。</summary>
    public sealed class BossSkillSet
    {
        public Func<BossSkill> Far;
        public Func<BossSkill> Near;
        public Func<BossSkill> SmallA;
        public Func<BossSkill> SmallB;
        public Func<BossSkill> Big;

        /// <summary>保留原本的螺旋彈幕。</summary>
        public bool KeepsSpiral;

        /// <summary>低血量時用一次前四隻的大技能。</summary>
        public bool Reviews;

        private static readonly Dictionary<string, BossSkillSet> Sets = new Dictionary<string, BossSkillSet>
        {
            {
                "neuron_core", new BossSkillSet
                {
                    Far = () => new BrainWave(), Near = () => new DendriteSweep(),
                    SmallA = () => new SynapseChain(), SmallB = () => new GradientDescent(), Big = () => new Backpropagation()
                }
            },
            {
                "ransom_mother", new BossSkillSet
                {
                    Far = () => new BlockCipher(), Near = () => new ChainWhip(),
                    SmallA = () => new EncryptedCover(), SmallB = () => new LateralSpread(), Big = () => new RansomLock()
                }
            },
            {
                "byzantine_core", new BossSkillSet
                {
                    Far = () => new DelayedPackets(), Near = () => new CollapseRing(),
                    SmallA = () => new ForgedMessage(), SmallB = () => new ForkedChain(), Big = () => new ConsensusVote()
                }
            },
            {
                "quantum_mother", new BossSkillSet
                {
                    Far = () => new BentBullets(), Near = () => new RepulsionField(),
                    SmallA = () => new Superposition(), SmallB = () => new EntangledShots(), Big = () => new EventHorizon()
                }
            },
            {
                "root_genesis", new BossSkillSet
                {
                    Far = () => new RootSpikes(), Near = () => new ArmSlam(),
                    SmallA = () => new KillNine(), SmallB = () => new ForkBomb(), Big = () => new RemoveAll(),
                    KeepsSpiral = true, Reviews = true
                }
            }
        };

        /// <summary>沒有這隻 Boss 時回傳 null。</summary>
        public static BossSkillSet For(string bossId)
        {
            BossSkillSet set;
            return bossId != null && Sets.TryGetValue(bossId, out set) ? set : null;
        }

        /// <summary>總複習：前四隻的大技能之一。</summary>
        public static BossSkill Review(int index)
        {
            switch (index)
            {
                case 0:
                    return new Backpropagation();
                case 1:
                    return new RansomLock();
                case 2:
                    return new ConsensusVote();
                default:
                    return new EventHorizon();
            }
        }
    }
}

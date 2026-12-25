using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第 2 關小 A 加密掩體：把玩家附近的掩體上鎖，再從掩體射出一圈子彈。</summary>
    public sealed class EncryptedCover : BossSkill
    {
        private const float SearchRange = 7f;

        public override string Id
        {
            get { return "encrypted_cover"; }
        }

        public override string Name
        {
            get { return "加密掩體"; }
        }

        public override string Hint
        {
            get { return "掩體被鎖住了，快離開"; }
        }

        protected override IEnumerator Run()
        {
            int count = Weakened ? 1 : SecondPhase ? 3 : 2;
            List<Vector2> spots = NearestCovers(PlayerPosition, count);
            float start = Random.Range(0f, 360f);
            for (int i = 0; spots.Count < count; i++)
            {
                // 附近掩體不夠：在玩家旁邊 3 單位放鎖定方塊
                spots.Add(Steering.ClampToWall(PlayerPosition, PlayerPosition + VectorUtil.Rotate(Vector2.right, start + 120f * i) * 3f));
            }

            var marks = new FloorMark[count];
            var icons = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                marks[i] = Scope.Keep(FloorMark.Circle(spots[i], 1.7f));
                icons[i] = Scope.Keep(Icon(marks[i].transform.position));
            }

            SkillMedia.Cue("cover_lock", Sfx.Warning, 0.9f);
            yield return Warn(0.55f, marks);
            Sprite calm = SkillMedia.Picture("lock");
            Sprite alert = SkillFx.Picture("ransom_lock_alert");
            for (float t = 0f; t < 0.35f; t += Dt)
            {
                foreach (FloorMark mark in marks)
                {
                    mark.Warn(0.6f + t);
                }

                for (int i = 0; i < count && calm != null && alert != null; i++)
                {
                    icons[i].sprite = Mathf.Repeat(t, 0.14f) < 0.07f ? alert : calm; // 快炸開了
                }

                yield return null;
            }

            foreach (SpriteRenderer icon in icons)
            {
                icon.enabled = false;
            }

            foreach (FloorMark mark in marks)
            {
                mark.Dangerous = false;
                FadeMark.Play(mark);
                SkillFx.Play("ransom_lock_burst", mark.Area.Center, 0.36f);
                float offset = Random.Range(0f, 45f);
                for (int k = 0; k < 8; k++)
                {
                    // 從掩體外緣射出，才不會一出現就撞到掩體自己
                    Vector2 direction = VectorUtil.Rotate(Vector2.right, offset + 45f * k);
                    BulletMotion.Skin(Fire(mark.Area.Center + direction * 1.45f, direction, 7f, 12), "ransom_bullet_wall");
                }
            }

            SkillMedia.Play("cover_burst", Sfx.Shockwave);
            yield return Wait(0.3f);
        }

        private static SpriteRenderer Icon(Vector2 position)
        {
            var go = new GameObject("CoverLock");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            Sprite picture = SkillMedia.Picture("lock");
            renderer.sprite = picture != null ? picture : ShapeSprites.Sector(0.6f, 360f);
            renderer.color = picture != null ? Color.white : FloorMark.Danger;
            renderer.sortingOrder = 25;
            go.transform.localScale = Vector3.one * (picture != null ? 1f : 1.1f / Mathf.Max(0.01f, renderer.sprite.bounds.size.x));
            return renderer;
        }

        /// <summary>離 point 最近的掩體中心；沒有地圖（Sandbox）時為空。</summary>
        private static List<Vector2> NearestCovers(Vector2 point, int count)
        {
            var result = new List<Vector2>();
            LevelData level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
            GameObject root = level != null ? GameObject.Find("Level" + level.levelNumber + "_Map/Covers") : null;
            if (root == null)
            {
                return result;
            }

            foreach (Transform cover in root.transform)
            {
                if (cover.gameObject.activeInHierarchy && Vector2.Distance(cover.position, point) <= SearchRange)
                {
                    result.Add(cover.position);
                }
            }

            result.Sort((a, b) => (a - point).sqrMagnitude.CompareTo((b - point).sqrMagnitude));
            if (result.Count > count)
            {
                result.RemoveRange(count, result.Count - count);
            }

            return result;
        }
    }

    /// <summary>第 2 關小 B 橫向擴散：一整排子彈橫掃全場，中間有缺口。</summary>
    public sealed class LateralSpread : BossSkill
    {
        private const float Speed = 5.5f;
        private const float Spacing = 0.75f;

        public override string Id
        {
            get { return "lateral_spread"; }
        }

        public override string Name
        {
            get { return "橫向擴散"; }
        }

        public override string Hint
        {
            get { return "找缺口"; }
        }

        protected override IEnumerator Run()
        {
            Rect arena = Runner.Arena;
            int rows = SecondPhase ? 2 : 1;
            float gap = Weakened ? 5f : 3.5f;
            float last = 0f;
            for (int i = 0; i < rows; i++)
            {
                bool fromLeft = PlayerPosition.x > arena.center.x;
                float x = fromLeft ? arena.xMin + 0.6f : arena.xMax - 0.6f;
                float offset = Random.Range(-5f, 5f);
                if (i > 0 && Mathf.Abs(offset - last) < 2f)
                {
                    offset = -offset; // 第二排的缺口換位置
                }

                last = offset;
                float center = BossSkillRules.GapCenter(PlayerPosition.y, offset, gap, arena.yMin, arena.yMax);
                FloorMark low = Column(x, arena.yMin, center - gap * 0.5f);
                FloorMark high = Column(x, center + gap * 0.5f, arena.yMax);
                SkillMedia.Cue("spread_warn", Sfx.Warning, 0.8f);
                yield return Warn(0.8f, low, high);
                Object.Destroy(low.gameObject);
                Object.Destroy(high.gameObject);
                Vector2 direction = fromLeft ? Vector2.right : Vector2.left;
                for (float y = arena.yMin + Spacing * 0.5f; y < arena.yMax; y += Spacing)
                {
                    var from = new Vector2(x, y);
                    if (!BossSkillRules.InGap(y, center, gap) &&
                        Physics2D.OverlapCircle(from, 0.15f, 1 << GameLayers.Environment) == null)
                    {
                        BulletMotion.Skin(Fire(from, direction, Speed, 14, arena.width / Speed + 1f), "ransom_bullet_wall");
                    }
                }

                SkillMedia.Play("spread", Sfx.Shoot);
                yield return Wait(0.8f);
            }

            yield return Wait(0.8f);
        }

        private FloorMark Column(float x, float bottom, float top)
        {
            float height = Mathf.Max(0.01f, top - bottom);
            FloorMark mark = Scope.Keep(FloorMark.Box(new Vector2(x, (bottom + top) * 0.5f), new Vector2(0.6f, height), 0f));
            mark.Dangerous = false; // 只標出子彈從哪裡來
            return mark;
        }
    }

    /// <summary>第 2 關大技能 勒索加密：擴散的波鎖住玩家的技能，打掉飄動的金鑰就解開；逾時自動扣核心解開。</summary>
    public sealed class RansomLock : BossSkill
    {
        private const float WaveSpeed = 7f;
        private const float WaveWidth = 0.9f;
        private const float WaveReach = 16f;
        private const float Countdown = 8f;
        private const int Ransom = 5;

        public override string Id
        {
            get { return "ransom_lock"; }
        }

        public override string Name
        {
            get { return "勒索加密"; }
        }

        public override string Hint
        {
            get { return "打掉金鑰就能解鎖"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 center = BossPosition;
            FloorMark warn = Scope.Keep(FloorMark.Circle(center, 2f));
            warn.Dangerous = false;
            SkillMedia.Cue("ransom_start", Sfx.Warning, 1f);
            yield return Warn(1f, warn);
            Object.Destroy(warn.gameObject);
            CircleMark ring = Scope.Keep(CircleMark.Create("RansomWave", 21));
            Color tint = ring.Wear("ransom_wave", 7f) ? Color.white : new Color(1f, 0.3f, 0.35f, 0.9f);
            SkillMedia.Play("ransom_wave", Sfx.Shockwave);
            for (float radius = 0.5f; radius < WaveReach; radius += WaveSpeed * Dt)
            {
                ring.Show(center, radius, tint);
                PlayerController player = Player;
                if (player != null && Mathf.Abs(Vector2.Distance(PlayerPosition, center) - radius) < WaveWidth * 0.5f)
                {
                    if (player.IsDodgeInvincible)
                    {
                        player.ReportDodged(Scaled(12)); // 閃避穿過波，算精準閃避
                        yield break;
                    }

                    ring.Hide();
                    LockSkills(player);
                    yield return Wait(0.6f);
                    yield break;
                }

                yield return null;
            }
        }

        private void LockSkills(PlayerController player)
        {
            int count = SecondPhase ? 2 : 1;
            var usable = new List<int>();
            var skills = player.GetComponent<PlayerSkillController>();
            for (int slot = 0; slot < 3; slot++)
            {
                if (skills != null && skills.CanUse(slot))
                {
                    usable.Add(slot);
                }
            }

            var kit = player.GetComponent<PlayerKit>();
            if (kit != null && kit.isActiveAndEnabled && kit.Ready > 0)
            {
                usable.Add(3); // F 專屬技能
            }

            List<int> locked = SkillLock.Choose(usable, count, max => Random.Range(0, max));
            if (locked.Count == 0)
            {
                Hurt(12, DamageWay.Blast); // 還沒有技能可以鎖
                return;
            }

            // 金鑰與倒數留在場上，Boss 繼續出招
            SkillScope scope = Runner.Linger();
            BossSkillRunner runner = Runner;
            float scale = DamageScale;
            string keys = string.Empty;
            foreach (int slot in locked)
            {
                int held = slot;
                SkillLock.Lock(held, Countdown + 0.5f);
                scope.OnClose(() => SkillLock.Unlock(held));
                keys += SkillLock.KeyName(held);
            }

            SlotMarks.Watch();
            NoticeUI.Show(keys + " 被加密！打掉金鑰就能解鎖", 2.4f);
            SkillMedia.Play("ransom_lock", Sfx.Warning);
            scope.Start(HoldKeys(scope, runner, locked, scale));
        }

        private static IEnumerator HoldKeys(SkillScope scope, BossSkillRunner runner, List<int> locked, float scale)
        {
            var targets = new List<SkillTarget>();
            var gold = new Color(1f, 0.82f, 0.29f, 1f);
            Vector2 center = PlayerPosition;
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < locked.Count; i++)
            {
                Vector2 spot = Steering.ClampToWall(center, center + VectorUtil.Rotate(Vector2.right, start + 180f * i) * 4.5f);
                SkillTarget key = scope.Keep(SkillTarget.Create("RansomKey", spot, 0.5f, 40, SkillMedia.Picture("key"), gold));
                key.Velocity = VectorUtil.Rotate(Vector2.right, Random.Range(0f, 360f)) * 0.9f;
                int slot = locked[i];
                key.Broken += broken =>
                {
                    SkillLock.Unlock(slot);
                    SkillFx.Play("ransom_key_broken", broken.Position, 0.8f);
                    SkillFx.Play("ransom_lock_burst", broken.Position, 0.36f, 0f, 0.7f);
                    SkillMedia.Play("ransom_unlock", Sfx.SkillUnlock);
                };
                targets.Add(key);
            }

            int second = 0;
            for (float t = 0f; t < Countdown; t += scope.Dt)
            {
                bool any = false;
                if (t >= second)
                {
                    second++;
                    SkillMedia.Play("ransom_tick", Sfx.Hover);
                }

                foreach (SkillTarget key in targets)
                {
                    if (key == null || !key.IsAlive)
                    {
                        continue;
                    }

                    any = true;
                    if (!Steering.IsClear(key.Position, key.Velocity, 0.6f))
                    {
                        key.Velocity = VectorUtil.Rotate(key.Velocity, 110f); // 碰到牆或掩體就轉向
                    }
                }

                if (!any)
                {
                    NoticeUI.Show("已解鎖", 1.2f);
                    runner.RequestStagger(1.5f);
                    yield break;
                }

                yield return null;
            }

            ResourceSystem resources = ResourceSystem.Instance;
            if (resources != null && resources.TakeRunCores(Ransom))
            {
                NoticeUI.Show("支付贖金：核心 −" + Ransom, 1.6f);
            }
            else if (Player != null)
            {
                CombatSystem.ApplyDamage(Player, Mathf.Max(1, Mathf.RoundToInt(15 * scale)), DamageSource.From(runner, DamageWay.Blast));
            }
        }
    }
}

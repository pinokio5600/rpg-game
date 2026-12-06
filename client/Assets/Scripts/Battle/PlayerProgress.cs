using System;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>
    /// 플레이어 레벨·경험치. 플레이어가 마지막 공격으로 몬스터를 잡으면 그 몬스터의 exp 를 얻는다.
    /// 레벨이 오르면 능력치(최대 HP, HP 회복, 공격력)가 오르고 HP가 가득 찬다. 수치는 units.json 의 progression.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class PlayerProgress : MonoBehaviour
    {
        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }               // 이번 레벨에서 모은 경험치
        public int ExpToNext => settings != null ? settings.ExpToNext(Level) : 0;
        public bool IsMaxLevel => settings != null && Level >= settings.maxLevel;
        /// <summary>이번 레벨 진행도 0~1 (최고 레벨이면 1).</summary>
        public float ExpRatio => IsMaxLevel ? 1f : (float)Exp / Mathf.Max(1, ExpToNext);

        public event Action<int> ExpGained;   // 얻은 경험치
        public event Action<int> LeveledUp;   // 새 레벨

        Unit self;
        ProgressionSettings settings;
        UnitStats baseStats;

        void Awake()
        {
            self = GetComponent<Unit>();
            var data = GameData.Load();
            settings = data.progression ?? new ProgressionSettings();
            baseStats = data.player;
        }

        void OnEnable() => Unit.AnyDied += OnAnyDied;
        void OnDisable() => Unit.AnyDied -= OnAnyDied;

        void OnAnyDied(Unit dead, Unit killer)
        {
            if (killer != self || dead == self || dead.Stats == null) return;
            AddExp(dead.Stats.exp);
        }

        /// <summary>저장된 레벨·경험치로 되돌린다 (불러오기용). HP는 가득 채운다.</summary>
        public void Restore(int level, int exp)
        {
            Level = Mathf.Clamp(level, 1, Mathf.Max(1, settings.maxLevel));
            Exp = IsMaxLevel ? 0 : Mathf.Clamp(exp, 0, Mathf.Max(0, ExpToNext - 1));
            ApplyLevelStats();
            self.RestoreFullHp();
        }

        public void AddExp(int amount)
        {
            if (amount <= 0 || IsMaxLevel || self.IsDead) return;
            Exp += amount;
            ExpGained?.Invoke(amount);

            while (!IsMaxLevel && Exp >= ExpToNext)
            {
                Exp -= ExpToNext;
                Level++;
                ApplyLevelStats();
                if (settings.fullHealOnLevelUp) self.RestoreFullHp();
                LeveledUp?.Invoke(Level);
            }
            if (IsMaxLevel) Exp = 0;
        }

        /// <summary>능력치 = 기본(데이터) + (레벨-1) x 레벨당 증가량. 항상 원본에서 다시 계산해 오차가 쌓이지 않게.</summary>
        void ApplyLevelStats()
        {
            if (self.Stats == null) return;
            int n = Level - 1;
            self.Stats.maxHp = baseStats.maxHp + settings.hpPerLevel * n;
            self.Stats.hpRegen = baseStats.hpRegen + settings.hpRegenPerLevel * n;
            self.Stats.attack = baseStats.attack + settings.attackPerLevel * n;
            self.Stats.maxMp = baseStats.maxMp + settings.mpPerLevel * n;
            self.Stats.mpRegen = baseStats.mpRegen + settings.mpRegenPerLevel * n;
        }
    }
}

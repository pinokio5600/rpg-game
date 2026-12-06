using System;
using Rpg.Battle;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Items
{
    /// <summary>
    /// 물약: 직접 마시기 + 자동 사용(HP가 일정 % 아래로 떨어지면).
    /// 한 번 마시면 cooldown 초 동안 다시 못 마신다 (직접·자동 공통).
    /// 수치는 units.json 의 autoPotion.
    /// </summary>
    [RequireComponent(typeof(Unit), typeof(PlayerInventory))]
    public class PotionAutoUse : MonoBehaviour
    {
        public bool AutoEnabled { get; private set; }
        public string ItemId => settings.itemId;
        public float Cooldown => settings.cooldown;
        /// <summary>다시 마실 수 있을 때까지 남은 비율 (1 = 방금 마심, 0 = 마실 수 있음).</summary>
        public float CooldownRatio => settings.cooldown > 0f ? Mathf.Clamp01((readyTime - Time.time) / settings.cooldown) : 0f;

        public event Action Changed; // 자동 켜고 끔 (UI·저장)

        Unit self;
        PlayerInventory inventory;
        AutoPotionSettings settings;
        float readyTime;
        bool warnedEmpty;

        void Awake()
        {
            self = GetComponent<Unit>();
            inventory = GetComponent<PlayerInventory>();
            settings = GameData.Load().autoPotion ?? new AutoPotionSettings();
        }

        public void SetAuto(bool on)
        {
            if (AutoEnabled == on) return;
            AutoEnabled = on;
            warnedEmpty = false;
            inventory.RaiseNotice(on ? $"물약 자동 사용 켜짐 (HP {settings.hpPercent:0}% 이하)" : "물약 자동 사용 꺼짐");
            Changed?.Invoke();
        }

        /// <summary>저장된 값으로 되돌림 (알림 없이).</summary>
        public void Restore(bool on)
        {
            AutoEnabled = on;
            Changed?.Invoke();
        }

        /// <summary>지금 한 병 마신다 (물약 칸을 눌렀을 때). 대기 중이거나 없으면 false.</summary>
        public bool DrinkNow()
        {
            if (self.IsDead || Time.time < readyTime) return false;
            if (inventory.CountOf(settings.itemId) <= 0)
            {
                inventory.RaiseNotice("물약이 없습니다");
                return false;
            }
            if (!inventory.Use(settings.itemId)) return false; // HP가 가득 차 있으면 Use 가 알림을 띄움
            readyTime = Time.time + settings.cooldown;
            return true;
        }

        void Update()
        {
            if (!AutoEnabled || self.Stats == null || self.IsDead || Time.time < readyTime) return;
            if (self.Hp > self.Stats.maxHp * settings.hpPercent / 100f) return;

            if (inventory.CountOf(settings.itemId) <= 0)
            {
                if (!warnedEmpty) inventory.RaiseNotice("물약이 없습니다");
                warnedEmpty = true;
                return;
            }
            warnedEmpty = false;
            if (inventory.Use(settings.itemId)) readyTime = Time.time + settings.cooldown;
        }
    }
}

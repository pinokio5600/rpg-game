using System;
using System.Collections.Generic;
using Rpg.Battle;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Items
{
    /// <summary>
    /// 플레이어 가방: 골드 + 아이템 칸. 플레이어가 잡은 몬스터의 드랍은 자동으로 주워 여기에 넣는다.
    /// 같은 아이템은 maxStack 까지 한 칸에 쌓인다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class PlayerInventory : MonoBehaviour
    {
        public int capacity = 30;

        public long Gold { get; private set; }
        public IReadOnlyList<ItemStack> Items => items;

        public event Action Changed;                // 가방 내용이 바뀜 (UI 갱신·저장)
        public event Action<int> GoldGained;        // 주운 골드
        public event Action<ItemDef, int> ItemGained; // 주운 아이템, 개수
        public event Action<string> Notice;         // 알림 ("가방이 가득 찼습니다" 등)

        readonly List<ItemStack> items = new List<ItemStack>();
        Unit self;

        void Awake() => self = GetComponent<Unit>();
        void OnEnable() => Unit.AnyDied += OnAnyDied;
        void OnDisable() => Unit.AnyDied -= OnAnyDied;

        void OnAnyDied(Unit dead, Unit killer)
        {
            if (killer != self || dead == self) return;
            foreach (var drop in DropTable.Roll(dead.Stats))
            {
                if (drop.itemId == ItemDatabase.GoldId) AddGold(drop.count);
                else AddItem(drop.itemId, drop.count);
            }
        }

        public void AddGold(long amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            GoldGained?.Invoke((int)amount);
            Changed?.Invoke();
        }

        /// <summary>아이템을 넣는다. 가방이 차서 못 넣은 만큼은 버려지고, 실제로 넣은 개수를 돌려준다.</summary>
        public int AddItem(string itemId, int count)
        {
            var def = ItemDatabase.Get(itemId);
            if (def == null)
            {
                Debug.LogWarning($"[Inventory] items.json 에 없는 아이템: {itemId}");
                return 0;
            }

            int left = count;
            int maxStack = Mathf.Max(1, def.maxStack);
            // 1) 이미 있는 칸에 쌓기
            foreach (var s in items)
            {
                if (left <= 0) break;
                if (s.itemId != itemId || s.count >= maxStack) continue;
                int put = Mathf.Min(left, maxStack - s.count);
                s.count += put;
                left -= put;
            }
            // 2) 빈 칸에 새로 넣기
            while (left > 0 && items.Count < capacity)
            {
                int put = Mathf.Min(left, maxStack);
                items.Add(new ItemStack(itemId, put));
                left -= put;
            }

            int added = count - left;
            if (added > 0)
            {
                ItemGained?.Invoke(def, added);
                Changed?.Invoke();
            }
            if (left > 0) Notice?.Invoke("가방이 가득 찼습니다");
            return added;
        }

        public int CountOf(string itemId)
        {
            int n = 0;
            foreach (var s in items) if (s.itemId == itemId) n += s.count;
            return n;
        }

        public bool Remove(string itemId, int count)
        {
            if (count <= 0 || CountOf(itemId) < count) return false;
            // 뒤쪽 칸부터 뺀다
            for (int i = items.Count - 1; i >= 0 && count > 0; i--)
            {
                var s = items[i];
                if (s.itemId != itemId) continue;
                int take = Mathf.Min(count, s.count);
                s.count -= take;
                count -= take;
                if (s.count <= 0) items.RemoveAt(i);
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>소모품 사용. 지금은 HP 회복만.</summary>
        public bool Use(string itemId)
        {
            var def = ItemDatabase.Get(itemId);
            if (def == null || !def.IsConsumable || CountOf(itemId) <= 0 || self.IsDead) return false;
            if (def.healAmount > 0f && self.Hp >= self.Stats.maxHp)
            {
                Notice?.Invoke("HP가 가득 차 있습니다");
                return false;
            }
            if (def.healAmount > 0f) self.Heal(def.healAmount);
            Remove(itemId, 1);
            return true;
        }

        /// <summary>저장된 내용으로 되돌린다 (불러오기용).</summary>
        public void Restore(long gold, List<ItemStack> saved)
        {
            Gold = Math.Max(0, gold);
            items.Clear();
            if (saved != null)
            {
                foreach (var s in saved)
                {
                    if (s == null || s.count <= 0 || ItemDatabase.Get(s.itemId) == null) continue;
                    if (items.Count >= capacity) break;
                    items.Add(new ItemStack(s.itemId, s.count));
                }
            }
            Changed?.Invoke();
        }

        /// <summary>저장용 복사본.</summary>
        public List<ItemStack> Snapshot()
        {
            var list = new List<ItemStack>(items.Count);
            foreach (var s in items) list.Add(new ItemStack(s.itemId, s.count));
            return list;
        }
    }
}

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
    /// 장비는 착용하면 가방에서 빠져 장비 칸으로 가고, 능력치(공격력)에 더해진다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class PlayerInventory : MonoBehaviour
    {
        public int capacity = 30;

        public long Gold { get; private set; }
        public IReadOnlyList<ItemStack> Items => items;
        public IReadOnlyDictionary<string, string> Equipped => equipped; // 장비 칸 → 아이템 id

        public event Action Changed;                // 가방 내용이 바뀜 (UI 갱신·저장)
        public event Action<int> GoldGained;        // 주운 골드
        public event Action<ItemDef, int> ItemGained; // 주운 아이템, 개수
        public event Action<string> Notice;         // 알림 ("가방이 가득 찼습니다" 등)
        public event Action<ItemDef> ItemUsed;      // 소모품을 썼음 (회복 숫자 표시 등)

        /// <summary>알림을 띄운다 (다른 기능이 가방 알림 줄을 같이 쓸 때).</summary>
        public void RaiseNotice(string message) => Notice?.Invoke(message);

        readonly List<ItemStack> items = new List<ItemStack>();
        readonly Dictionary<string, string> equipped = new Dictionary<string, string>();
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

            int left = Put(def, count);
            int added = count - left;
            if (added > 0)
            {
                ItemGained?.Invoke(def, added);
                Changed?.Invoke();
            }
            if (left > 0) Notice?.Invoke("가방이 가득 찼습니다");
            return added;
        }

        /// <summary>가방 칸에 넣기만 한다 (알림 없음). 못 넣은 개수를 돌려준다.</summary>
        int Put(ItemDef def, int count)
        {
            string itemId = def.id;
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
            return left;
        }

        // ---------- 장비 ----------

        public string GetEquipped(string slot) => equipped.TryGetValue(slot, out var id) ? id : null;

        /// <summary>가방 index 칸의 장비를 낀다. 그 자리에 낀 게 있으면 가방으로 돌려보낸다.</summary>
        public bool Equip(int bagIndex)
        {
            if (bagIndex < 0 || bagIndex >= items.Count) return false;
            var stack = items[bagIndex];
            var def = ItemDatabase.Get(stack.itemId);
            if (def == null || !def.IsEquipment || string.IsNullOrEmpty(def.slot)) return false;

            // 가방에서 1개 빼기
            stack.count--;
            if (stack.count <= 0) items.RemoveAt(bagIndex);

            // 원래 끼던 것은 가방으로 (방금 칸이 비었으니 대개 들어감)
            var old = GetEquipped(def.slot);
            if (old != null)
            {
                var oldDef = ItemDatabase.Get(old);
                if (oldDef != null && Put(oldDef, 1) > 0)
                {
                    // 못 넣으면 되돌리고 취소
                    Put(def, 1);
                    Notice?.Invoke("가방이 가득 차서 바꿀 수 없습니다");
                    Changed?.Invoke();
                    return false;
                }
            }

            equipped[def.slot] = def.id;
            ApplyEquipStats();
            Debug.Log($"[Inventory] 착용: {def.slot} = {def.id}" + (old != null ? $" (가방으로: {old})" : ""));
            Notice?.Invoke($"{def.displayName} 착용");
            Changed?.Invoke();
            return true;
        }

        /// <summary>장비를 벗어 가방에 넣는다.</summary>
        public bool Unequip(string slot)
        {
            var id = GetEquipped(slot);
            var def = ItemDatabase.Get(id);
            if (def == null) return false;
            if (Put(def, 1) > 0)
            {
                Notice?.Invoke("가방이 가득 찼습니다");
                return false;
            }
            equipped.Remove(slot);
            ApplyEquipStats();
            Debug.Log($"[Inventory] 해제: {slot} = {id} → 가방");
            Notice?.Invoke($"{def.displayName} 해제");
            Changed?.Invoke();
            return true;
        }

        /// <summary>낀 장비의 보너스를 모두 더해 캐릭터에 적용.</summary>
        void ApplyEquipStats()
        {
            float attack = 0f;
            foreach (var id in equipped.Values)
            {
                var def = ItemDatabase.Get(id);
                if (def != null) attack += def.attackBonus;
            }
            self.AttackBonus = attack;

            // 무기 종류에 맞는 공격 동작 (없으면 맨손)
            var weapon = ItemDatabase.Get(GetEquipped("weapon"));
            AttackProfile profile = null;
            if (weapon != null && !string.IsNullOrEmpty(weapon.weaponType) && self.Stats?.weaponAttacks != null)
                profile = System.Array.Find(self.Stats.weaponAttacks, p => p.weaponType == weapon.weaponType);
            self.SetAttackProfile(profile);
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
            ItemUsed?.Invoke(def);
            return true;
        }

        /// <summary>저장된 내용으로 되돌린다 (불러오기용).</summary>
        public void Restore(long gold, List<ItemStack> saved, List<EquipEntry> savedEquipped)
        {
            equipped.Clear();
            if (savedEquipped != null)
            {
                foreach (var e in savedEquipped)
                {
                    var def = e != null ? ItemDatabase.Get(e.itemId) : null;
                    if (def != null && def.IsEquipment && def.slot == e.slot) equipped[e.slot] = e.itemId;
                    else Debug.LogWarning($"[Inventory] 저장된 장비를 불러오지 못함: {e?.slot} = {e?.itemId}");
                }
            }
            ApplyEquipStats();

            Gold = Math.Max(0, gold);
            items.Clear();
            if (saved != null)
            {
                foreach (var s in saved)
                {
                    if (s == null || s.count <= 0) continue;
                    if (ItemDatabase.Get(s.itemId) == null)
                    {
                        Debug.LogWarning($"[Inventory] items.json 에 없는 저장 아이템이라 뺌: {s.itemId} x{s.count}");
                        continue;
                    }
                    if (items.Count >= capacity) break;
                    items.Add(new ItemStack(s.itemId, s.count));
                }
            }
            Changed?.Invoke();
        }

        public List<EquipEntry> SnapshotEquipped()
        {
            var list = new List<EquipEntry>();
            foreach (var kv in equipped) list.Add(new EquipEntry { slot = kv.Key, itemId = kv.Value });
            return list;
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

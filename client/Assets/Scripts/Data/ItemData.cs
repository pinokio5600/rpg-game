using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rpg.Data
{
    /// <summary>아이템 정의. 값은 Resources/Data/items.json 에서 읽는다.</summary>
    [Serializable]
    public class ItemDef
    {
        public string id;
        public string displayName;
        public string type;        // consumable(소모품) / material(잡템·재료) / equipment(장비)
        public string slot;        // 장비: 끼는 자리 (weapon ...)
        public string weaponType;  // 무기: 종류 (sword ...) → units.json 의 weaponAttacks 에서 공격 동작을 고름
        public float bladeLength;  // 무기: 손에 보이는 날 길이(m). 무기 모델이 생기기 전 임시 모양용
        public string description;
        public int maxStack = 1;   // 한 칸에 쌓이는 최대 개수 (1 = 안 쌓임)
        public string color;       // 아이콘 대신 쓰는 색 (#RRGGBB). 아이콘 그림이 생기면 교체
        public float healAmount;   // 소모품: HP 회복량
        public float attackBonus;  // 장비: 공격력 증가
        public int sellPrice;

        public bool IsConsumable => type == "consumable";
        public bool IsEquipment => type == "equipment";

        public Color UiColor => ColorUtility.TryParseHtmlString(color, out var c) ? c : Color.gray;
    }

    /// <summary>장비 칸 하나에 낀 아이템 (저장용).</summary>
    [Serializable]
    public class EquipEntry
    {
        public string slot;
        public string itemId;
    }

    /// <summary>장비 칸 종류와 화면에 보일 이름. 갑옷·장신구는 여기에 추가.</summary>
    public static class EquipSlots
    {
        public static readonly string[] All = { "weapon" };

        public static string DisplayName(string slot) => slot switch
        {
            "weapon" => "무기",
            _ => slot,
        };
    }

    /// <summary>가방 한 칸: 어떤 아이템이 몇 개.</summary>
    [Serializable]
    public class ItemStack
    {
        public string itemId;
        public int count;

        public ItemStack() { }
        public ItemStack(string itemId, int count)
        {
            this.itemId = itemId;
            this.count = count;
        }
    }

    [Serializable]
    class ItemDataRoot
    {
        public ItemDef[] items;
    }

    public static class ItemDatabase
    {
        public const string GoldId = "gold";

        static Dictionary<string, ItemDef> byId;

        public static ItemDef Get(string id)
        {
            if (byId == null) Load();
            return id != null && byId.TryGetValue(id, out var def) ? def : null;
        }

        static void Load()
        {
            byId = new Dictionary<string, ItemDef>();
            var text = Resources.Load<TextAsset>("Data/items");
            if (text == null) throw new Exception("Resources/Data/items.json 이 없습니다.");
            var root = JsonUtility.FromJson<ItemDataRoot>(text.text);
            foreach (var item in root.items) byId[item.id] = item;
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => byId = null;
#endif
    }

    /// <summary>
    /// 몬스터를 잡았을 때 무엇이 떨어지는지 정한다.
    /// 지금은 게임 안에서 굴리지만, 서버 연동 때는 서버가 정하고 결과만 받는다 (이 함수만 교체).
    /// </summary>
    public static class DropTable
    {
        public static List<ItemStack> Roll(UnitStats monster)
        {
            var result = new List<ItemStack>();
            if (monster == null) return result;

            if (monster.goldMax > 0)
            {
                int gold = UnityEngine.Random.Range(monster.goldMin, monster.goldMax + 1);
                if (gold > 0) result.Add(new ItemStack(ItemDatabase.GoldId, gold));
            }
            if (monster.drops == null) return result;

            foreach (var d in monster.drops)
            {
                if (UnityEngine.Random.value >= d.chance) continue;
                int min = Mathf.Max(1, d.min);
                int count = UnityEngine.Random.Range(min, Mathf.Max(min, d.max) + 1);
                result.Add(new ItemStack(d.itemId, count));
            }
            return result;
        }
    }
}

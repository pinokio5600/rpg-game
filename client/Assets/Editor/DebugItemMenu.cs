using Rpg.Data;
using Rpg.Items;
using Rpg.Save;
using UnityEditor;
using UnityEngine;

namespace Rpg.EditorTools
{
    /// <summary>
    /// 개발용: 아이템 받기. 플레이 중이면 가방에 바로, 아니면 저장 파일에 넣는다 (다음 플레이에 가방에 있음).
    /// </summary>
    public static class DebugItemMenu
    {
        [MenuItem("RPG/테스트 아이템 받기/녹슨 단검")]
        static void GiveDagger() => Give("rusty_dagger", 1);

        [MenuItem("RPG/테스트 아이템 받기/빨간 물약 x10")]
        static void GivePotions() => Give("potion_red", 10);

        [MenuItem("RPG/테스트 아이템 받기/골드 1000")]
        static void GiveGold() => Give(ItemDatabase.GoldId, 1000);

        static void Give(string itemId, int count)
        {
            if (Application.isPlaying)
            {
                var inv = Object.FindAnyObjectByType<PlayerInventory>();
                if (inv == null)
                {
                    Debug.LogWarning("[Debug] 플레이어 가방을 찾지 못했습니다.");
                    return;
                }
                if (itemId == ItemDatabase.GoldId) inv.AddGold(count);
                else inv.AddItem(itemId, count);
                Debug.Log($"[Debug] 가방에 넣음: {itemId} x{count}");
                return;
            }

            var data = SaveStore.Load();
            if (itemId == ItemDatabase.GoldId) data.gold += count;
            else data.items.Add(new ItemStack(itemId, count));
            SaveStore.Save(data);
            Debug.Log($"[Debug] 저장 파일에 넣음: {itemId} x{count} (다음 플레이 때 가방에 있음)");
        }
    }
}

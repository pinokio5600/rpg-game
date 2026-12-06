using Rpg.Battle;
using Rpg.Items;
using UnityEngine;

namespace Rpg.Save
{
    /// <summary>
    /// 플레이어 진행(레벨·경험치·처치 수·골드·아이템·장비)을 실시간 저장한다.
    /// - 시작할 때 불러와 적용
    /// - 바뀌면 바로 저장 (단, 1초에 최대 한 번)
    /// - 앱이 백그라운드로 가거나 꺼질 때도 저장 (모바일은 강제 종료가 잦다)
    /// </summary>
    [DefaultExecutionOrder(10)] // PlayerAutoHunt.Start(능력치 준비) 뒤에 불러오기
    [RequireComponent(typeof(PlayerProgress), typeof(PlayerAutoHunt), typeof(PlayerInventory))]
    public class PlayerSave : MonoBehaviour
    {
        public float minSaveInterval = 1f;

        PlayerProgress progress;
        PlayerAutoHunt hunter;
        PlayerInventory inventory;
        PotionAutoUse potion;
        bool loaded, dirty;
        float nextSaveTime;

        void Awake()
        {
            progress = GetComponent<PlayerProgress>();
            hunter = GetComponent<PlayerAutoHunt>();
            inventory = GetComponent<PlayerInventory>();
            potion = GetComponent<PotionAutoUse>(); // 없을 수도 있음 (세팅 메뉴를 다시 돌리기 전 프리팹)
        }

        void Start()
        {
            var data = SaveStore.Load();
            progress.Restore(data.level, data.exp);
            hunter.RestoreKills(data.kills);
            inventory.Restore(data.gold, data.items, data.equipped);
            if (potion != null) potion.Restore(data.autoPotion);
            loaded = true;
            dirty = false; // 불러오면서 생긴 변경은 저장할 필요 없음
            Debug.Log($"[Save] 불러옴: Lv {data.level}, EXP {data.exp}, Kills {data.kills}, Gold {data.gold}, 아이템 {data.items.Count}칸  ({SaveStore.FilePath})");
        }

        void OnEnable()
        {
            progress.ExpGained += MarkDirty;
            progress.LeveledUp += MarkDirty;
            inventory.Changed += OnInventoryChanged;
            if (potion != null) potion.Changed += OnInventoryChanged;
            Unit.AnyDied += OnAnyDied;
        }

        void OnDisable()
        {
            progress.ExpGained -= MarkDirty;
            progress.LeveledUp -= MarkDirty;
            inventory.Changed -= OnInventoryChanged;
            if (potion != null) potion.Changed -= OnInventoryChanged;
            Unit.AnyDied -= OnAnyDied;
            SaveIfDirty(); // 플레이 종료·씬 전환
        }

        void OnAnyDied(Unit dead, Unit killer) => dirty = true; // 처치 수 변화
        void MarkDirty(int _) => dirty = true;
        void OnInventoryChanged() => dirty = true;

        void Update()
        {
            if (dirty && Time.unscaledTime >= nextSaveTime) SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveIfDirty();
        }

        void OnApplicationQuit() => SaveIfDirty();

        void SaveIfDirty()
        {
            if (dirty) SaveNow();
        }

        void SaveNow()
        {
            if (!loaded) return; // 불러오기 전에 덮어쓰지 않게
            dirty = false;
            nextSaveTime = Time.unscaledTime + minSaveInterval;
            SaveStore.Save(new SaveData
            {
                level = progress.Level,
                exp = progress.Exp,
                kills = hunter.Kills,
                gold = inventory.Gold,
                items = inventory.Snapshot(),
                equipped = inventory.SnapshotEquipped(),
                autoPotion = potion != null && potion.AutoEnabled,
            });
        }
    }
}

using Rpg.Battle;
using UnityEngine;

namespace Rpg.Save
{
    /// <summary>
    /// 플레이어 진행(레벨·경험치·처치 수)을 실시간 저장한다.
    /// - 시작할 때 불러와 적용
    /// - 바뀌면 바로 저장 (단, 1초에 최대 한 번)
    /// - 앱이 백그라운드로 가거나 꺼질 때도 저장 (모바일은 강제 종료가 잦다)
    /// </summary>
    [DefaultExecutionOrder(10)] // PlayerAutoHunt.Start(능력치 준비) 뒤에 불러오기
    [RequireComponent(typeof(PlayerProgress), typeof(PlayerAutoHunt))]
    public class PlayerSave : MonoBehaviour
    {
        public float minSaveInterval = 1f;

        PlayerProgress progress;
        PlayerAutoHunt hunter;
        bool loaded, dirty;
        float nextSaveTime;

        void Awake()
        {
            progress = GetComponent<PlayerProgress>();
            hunter = GetComponent<PlayerAutoHunt>();
        }

        void Start()
        {
            var data = SaveStore.Load();
            progress.Restore(data.level, data.exp);
            hunter.RestoreKills(data.kills);
            loaded = true;
            Debug.Log($"[Save] 불러옴: Lv {data.level}, EXP {data.exp}, Kills {data.kills}  ({SaveStore.FilePath})");
        }

        void OnEnable()
        {
            progress.ExpGained += MarkDirty;
            progress.LeveledUp += MarkDirty;
            Unit.AnyDied += OnAnyDied;
        }

        void OnDisable()
        {
            progress.ExpGained -= MarkDirty;
            progress.LeveledUp -= MarkDirty;
            Unit.AnyDied -= OnAnyDied;
            SaveIfDirty(); // 플레이 종료·씬 전환
        }

        void OnAnyDied(Unit dead, Unit killer) => dirty = true; // 처치 수 변화
        void MarkDirty(int _) => dirty = true;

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
            });
        }
    }
}

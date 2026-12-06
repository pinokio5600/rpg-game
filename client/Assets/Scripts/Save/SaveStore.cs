using System;
using System.Collections.Generic;
using System.IO;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Save
{
    /// <summary>저장 내용. 항목을 추가할 땐 version 을 올리고, 예전 파일은 Load 에서 새 형식으로 맞춘다.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 4; // 2: 골드·아이템, 3: 착용 장비, 4: 물약 자동 사용

        public int version = CurrentVersion;
        public int level = 1;
        public int exp;
        public int kills;
        public long gold;
        public List<ItemStack> items = new List<ItemStack>();
        public List<EquipEntry> equipped = new List<EquipEntry>();
        public bool autoPotion;
        public string savedAt; // 마지막 저장 시각 (UTC, 확인용)
    }

    /// <summary>
    /// 폰 안의 앱 전용 폴더에 JSON 파일로 저장한다.
    /// 2개월차에 서버 저장으로 바꿀 때 이 클래스만 서버 API 호출로 교체한다.
    /// </summary>
    public static class SaveStore
    {
        const string FileName = "save.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new SaveData();
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null) return new SaveData();
                data.items ??= new List<ItemStack>();     // 버전 1 파일엔 없음
                data.equipped ??= new List<EquipEntry>(); // 버전 2 이하 파일엔 없음
                data.version = SaveData.CurrentVersion;
                return data;
            }
            catch (Exception e)
            {
                // 파일이 깨졌으면 처음부터 (게임이 멈추지 않게)
                Debug.LogWarning($"[Save] 저장 파일을 읽지 못해 새로 시작합니다: {e.Message}");
                return new SaveData();
            }
        }

        public static void Save(SaveData data)
        {
            try
            {
                data.version = SaveData.CurrentVersion;
                data.savedAt = DateTime.UtcNow.ToString("o");
                // 임시 파일에 다 쓴 뒤 바꿔치기: 쓰는 도중 앱이 꺼져도 예전 저장은 남는다
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] 저장 실패: {e.Message}");
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}

using System;
using UnityEngine;

namespace Rpg.Data
{
    /// <summary>캐릭터·몬스터 능력치. 값은 Resources/Data/units.json 에서 읽는다 (코드에 수치를 넣지 않는다).</summary>
    [Serializable]
    public class UnitStats
    {
        public string id;
        public string displayName;
        public float maxHp;
        public float hpRegen;          // 초당 HP 회복
        public float maxMp;            // 스킬에 쓰는 MP (0 = MP 없음)
        public float mpRegen;          // 초당 MP 회복
        public float attack;           // 한 번 맞힐 때 피해
        public float attackRange;      // 공격 거리(m)
        public float attackSpeed = 1f; // 기본 공격 속도 배율 (1 = 동작 원래 속도, 1.2 = 20% 빠름)
        public float attackInterval;   // 공격 시작 간격(초, 공격 속도 1 기준)
        public float attackDuration;   // 공격 동작 동안 다른 행동 못 함(초)
        public float[] hitTimes;       // 공격 동작 시작 후 피해가 들어가는 시점들(초). 연속 공격이면 여러 개
        public bool hitInterruptsAttack; // 맞으면 공격이 끊기는지
        public bool playHitReaction;     // 맞을 때 비틀거리는 동작을 하는지 (false면 피해만 받고 하던 행동 계속)
        public float moveSpeed;        // m/초
        public float height;           // 모델 키(m)
        public float aggroRange;       // 이 거리 안에 들어오면 먼저 공격 (0 = 맞기 전엔 가만히)
        public float respawnSeconds;   // 시체가 사라진 뒤 다시 나타나기까지(초)
        public int exp;                // 몬스터: 잡았을 때 주는 경험치
        public AttackProfile[] weaponAttacks; // 플레이어: 무기 종류별 공격 동작 (맨손은 위의 attack... 값)
        public int goldMin, goldMax;   // 몬스터: 떨어뜨리는 골드 범위
        public DropEntry[] drops;      // 몬스터: 아이템 드랍표

        /// <summary>유닛마다 따로 쓰는 복사본 (레벨업으로 능력치가 바뀌어도 원본 데이터는 그대로).</summary>
        public UnitStats Clone() => (UnitStats)MemberwiseClone();
    }

    /// <summary>무기 종류별 공격: 어떤 동작(Animator 상태)을 어떤 타이밍으로.</summary>
    [Serializable]
    public class AttackProfile
    {
        public string weaponType;      // sword ...
        public string state;           // Animator 상태 이름 (AttackSword ...)
        public float attackInterval;
        public float attackDuration;
        public float[] hitTimes;
    }

    /// <summary>물약 자동 사용: HP 가 hpPercent% 아래면 itemId 를 마신다. 한 번 마시면 cooldown 초 동안 다시 못 마심.</summary>
    [Serializable]
    public class AutoPotionSettings
    {
        public string itemId = "potion_red";
        public float hpPercent = 50f;
        public float cooldown = 1f;
    }

    /// <summary>드랍표 한 줄: chance(0~1) 확률로 min~max 개.</summary>
    [Serializable]
    public class DropEntry
    {
        public string itemId;
        public float chance;
        public int min = 1;
        public int max = 1;
    }

    /// <summary>
    /// 플레이어 성장. 다음 레벨까지 필요 경험치 = expBase x 레벨^expExponent.
    /// 레벨이 1 오를 때마다 능력치가 ...PerLevel 만큼 오른다.
    /// </summary>
    [Serializable]
    public class ProgressionSettings
    {
        public int maxLevel = 50;
        public float expBase = 30f;
        public float expExponent = 1.5f;
        public float hpPerLevel;
        public float hpRegenPerLevel;
        public float mpPerLevel;
        public float mpRegenPerLevel;
        public float attackPerLevel;
        public bool fullHealOnLevelUp = true;

        public int ExpToNext(int level) =>
            level >= maxLevel ? 0 : Math.Max(1, (int)Math.Round(expBase * Math.Pow(level, expExponent)));
    }

    [Serializable]
    public class SpawnSettings
    {
        public string monsterId;
        public int count;
        public float radius;
        public float minDistanceFromPlayer;
        public float corpseSeconds;
    }

    [Serializable]
    public class GameDataRoot
    {
        public UnitStats player;
        public UnitStats[] monsters;
        public ProgressionSettings progression;
        public AutoPotionSettings autoPotion;
        public SpawnSettings spawn;

        public UnitStats FindMonster(string id) => Array.Find(monsters, m => m.id == id);
    }

    public static class GameData
    {
        static GameDataRoot cached;

        public static GameDataRoot Load()
        {
            if (cached != null) return cached;
            var text = Resources.Load<TextAsset>("Data/units");
            if (text == null) throw new Exception("Resources/Data/units.json 이 없습니다.");
            cached = JsonUtility.FromJson<GameDataRoot>(text.text);
            return cached;
        }

#if UNITY_EDITOR
        // 플레이 모드를 다시 시작할 때 JSON 수정 내용이 반영되도록
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cached = null;
#endif
    }
}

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
        public int exp;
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

using Rpg.Data;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>자동사냥: 가장 가까운 몬스터를 찾아가서 공격한다.</summary>
    [RequireComponent(typeof(Unit))]
    public class PlayerAutoHunt : MonoBehaviour
    {
        public bool autoHunt = true;

        public Unit Self { get; private set; }
        public Unit Target { get; private set; }
        public int Kills { get; private set; }

        void Awake() => Self = GetComponent<Unit>();

        // 길찾기 지도가 만들어진 뒤(Awake 이후)에 초기화한다
        void Start() => Self.Init(GameData.Load().player);

        void OnEnable() => Unit.AnyDied += OnAnyDied;
        void OnDisable() => Unit.AnyDied -= OnAnyDied;

        void OnAnyDied(Unit dead, Unit killer)
        {
            if (killer == Self && dead != Self) Kills++;
        }

        void Update()
        {
            if (Self.Stats == null || Self.IsDead || Self.IsBusy) return;

            if (!autoHunt)
            {
                Self.Play("Idle");
                return;
            }

            if (Target == null || Target.IsDead) Target = FindNearestMonster();
            if (Target == null)
            {
                Self.Play("Idle");
                return;
            }

            var targetPos = Target.transform.position;
            if (Unit.FlatDistance(transform.position, targetPos) > Self.Stats.attackRange)
            {
                Self.MoveTowards(targetPos);
                return;
            }

            Self.FaceTowards(targetPos);
            if (Self.CanAttack) Self.Attack(Target);
            else if (!Self.InAttackCycle) Self.Play("Idle");
        }

        Unit FindNearestMonster()
        {
            Unit best = null;
            float bestDist = float.MaxValue;
            foreach (var m in MonsterAI.All)
            {
                if (m.Self.IsDead) continue;
                float d = Unit.FlatDistance(transform.position, m.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = m.Self;
                }
            }
            return best;
        }
    }
}

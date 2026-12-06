using Rpg.Data;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>
    /// 자동사냥: 가장 가까운 몬스터를 찾아가서 공격한다.
    /// 화면을 눌러 이동 명령을 주면 그곳까지 먼저 걸어가고, 도착하면 (AUTO 가 켜져 있을 때) 다시 사냥한다.
    /// AUTO 를 끄면 지금 싸우던 몬스터만 마저 잡고 멈춘다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class PlayerAutoHunt : MonoBehaviour
    {
        public bool autoHunt = true;

        public Unit Self { get; private set; }
        public Unit Target { get; private set; }
        public int Kills { get; private set; }
        public bool HasMoveOrder { get; private set; }

        /// <summary>저장된 처치 수로 되돌린다 (불러오기용).</summary>
        public void RestoreKills(int kills) => Kills = Mathf.Max(0, kills);

        const float ArriveDistance = 0.25f;
        Vector3 moveOrder;
        float moveOrderGiveUpTime;

        /// <summary>터치 이동: 지정한 곳으로 걸어간다 (자동사냥보다 우선).</summary>
        public void MoveTo(Vector3 point)
        {
            moveOrder = point;
            HasMoveOrder = true;
            // 막혀서 못 가는 곳이면 예상 시간의 2배가 지나면 포기
            float dist = Unit.FlatDistance(transform.position, point);
            moveOrderGiveUpTime = Time.time + 1f + 2f * dist / Mathf.Max(0.1f, Self.Stats.moveSpeed);
            Target = null;
        }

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

            if (HasMoveOrder)
            {
                if (Unit.FlatDistance(transform.position, moveOrder) > ArriveDistance && Time.time < moveOrderGiveUpTime)
                {
                    Self.MoveTowards(moveOrder);
                    return;
                }
                HasMoveOrder = false;
            }

            // AUTO 를 꺼도 지금 싸우던 몬스터는 끝까지 잡는다. 새 대상은 AUTO 일 때만 찾는다
            if (Target == null || Target.IsDead) Target = autoHunt ? FindNearestMonster() : null;
            if (Target == null)
            {
                if (!Self.InAttackCycle) Self.Play("Idle");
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

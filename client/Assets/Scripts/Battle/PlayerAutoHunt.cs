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

        void Awake()
        {
            Self = GetComponent<Unit>();
            Self.Init(GameData.Load().player);
        }

        void Update()
        {
            if (Self.IsDead || Self.IsBusy) return;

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
            if (best != null) best.Died += OnTargetDied;
            return best;
        }

        void OnTargetDied(Unit u)
        {
            u.Died -= OnTargetDied;
            Kills++;
        }
    }
}

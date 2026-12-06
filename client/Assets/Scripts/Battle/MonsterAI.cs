using System.Collections.Generic;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>몬스터: 맞으면(또는 aggroRange 안에 들어오면) 플레이어를 쫓아가 반격한다.</summary>
    [RequireComponent(typeof(Unit))]
    public class MonsterAI : MonoBehaviour
    {
        public static readonly List<MonsterAI> All = new List<MonsterAI>();

        public Unit Self { get; private set; }
        Unit player;
        bool aggro;

        void Awake() => Self = GetComponent<Unit>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            var hunter = FindAnyObjectByType<PlayerAutoHunt>();
            if (hunter != null) player = hunter.Self;
            Self.Damaged += (_, from, __) => aggro = true;
        }

        void Update()
        {
            if (Self.Stats == null || Self.IsDead || Self.IsBusy) return;
            if (player == null || player.IsDead)
            {
                aggro = false;
                Self.Play("Idle");
                return;
            }

            var playerPos = player.transform.position;
            float d = Unit.FlatDistance(transform.position, playerPos);
            if (!aggro && Self.Stats.aggroRange > 0f && d <= Self.Stats.aggroRange) aggro = true;
            if (!aggro)
            {
                Self.Play("Idle");
                return;
            }

            if (d > Self.Stats.attackRange)
            {
                Self.MoveTowards(playerPos);
                return;
            }

            Self.FaceTowards(playerPos);
            if (Self.CanAttack) Self.Attack(player);
            else if (!Self.InAttackCycle) Self.Play("Idle");
        }
    }
}

using System;
using System.Collections;
using Rpg.Data;
using UnityEngine;
using UnityEngine.AI;

namespace Rpg.Battle
{
    /// <summary>
    /// 캐릭터·몬스터 공통: HP, 이동, 공격, 피격, 사망, 애니메이션 재생.
    /// 무엇을 할지는 PlayerAutoHunt / MonsterAI 가 정하고, 이 클래스는 실제로 하는 일만 맡는다.
    /// Animator 상태 이름: Idle, Move, Attack, Hit, Die
    /// 이동은 NavMeshAgent 로 길을 찾아 장애물(나무·바위)을 돌아간다. 길찾기 지도가 없으면 직선 이동.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        const float HitLockSeconds = 0.45f;
        const float TurnSpeed = 720f; // 도/초

        public UnitStats Stats { get; private set; }
        public float Hp { get; private set; }
        public float Mp { get; private set; }
        public bool IsDead => Stats != null && Hp <= 0f;
        public bool IsBusy => Time.time < lockUntil;
        public bool CanAttack => !IsDead && !IsBusy && Time.time >= nextAttackTime;
        /// <summary>공격 주기 안(다음 공격 전까지). 이때는 대기 동작으로 바꾸지 않고 공격 자세를 유지한다.</summary>
        public bool InAttackCycle => Time.time < nextAttackTime;

        /// <summary>물약·스킬 등으로 바뀌는 추가 공격 속도 배율 (1 = 효과 없음, 1.3 = 30% 빠름).</summary>
        public float AttackSpeedBonus { get; set; } = 1f;

        /// <summary>최종 공격 속도 = 기본(데이터) x 추가 배율. 동작 재생 속도·공격 간격·타격 시점에 모두 적용.</summary>
        public float AttackSpeed => Mathf.Max(0.1f, (Stats.attackSpeed > 0f ? Stats.attackSpeed : 1f) * AttackSpeedBonus);

        /// <summary>장비 등으로 붙는 추가 공격력. 최종 공격력 = 데이터(+레벨) + 이 값.</summary>
        public float AttackBonus { get; set; }
        public float AttackPower => (Stats != null ? Stats.attack : 0f) + AttackBonus;

        /// <summary>지금 쓰는 공격 동작. 무기를 끼면 그 무기의 것, 아니면 데이터의 기본(맨손) 공격.</summary>
        public string AttackState => attackProfile != null && HasState(attackProfile.state) ? attackProfile.state : "Attack";
        float AttackInterval => attackProfile != null && AttackState == attackProfile.state ? attackProfile.attackInterval : Stats.attackInterval;
        float AttackDuration => attackProfile != null && AttackState == attackProfile.state ? attackProfile.attackDuration : Stats.attackDuration;
        float[] HitTimes => attackProfile != null && AttackState == attackProfile.state ? attackProfile.hitTimes : Stats.hitTimes;
        AttackProfile attackProfile;

        /// <summary>무기를 바꿀 때 공격 동작을 바꾼다 (null = 맨손).</summary>
        public void SetAttackProfile(AttackProfile profile) => attackProfile = profile;

        bool HasState(string state) =>
            animator != null && !string.IsNullOrEmpty(state) && animator.HasState(0, Animator.StringToHash(state));

        public event Action<Unit> Died;
        /// <summary>어떤 유닛이든 죽으면 (죽은 쪽, 마지막으로 때린 쪽). 처치 수·경험치 계산용.</summary>
        public static event Action<Unit, Unit> AnyDied;
        /// <summary>어떤 유닛이든 준비되면 (HP바 붙이기용).</summary>
        public static event Action<Unit> AnyInitialized;
        /// <summary>어떤 유닛이든 맞으면 (맞은 쪽, 때린 쪽, 피해). 데미지 숫자용.</summary>
        public static event Action<Unit, Unit, float> AnyDamaged;
        public event Action<Unit, Unit, float> Damaged; // (맞은 쪽, 때린 쪽, 피해)

        Animator animator;
        string currentState;
        float lockUntil;
        float nextAttackTime;
        Coroutine attackRoutine;
        NavMeshAgent agent;
        int lastMoveFrame = -1;
        Vector3 lastDestination = new Vector3(float.NaN, 0f, 0f);

        bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;

        public void Init(UnitStats stats)
        {
            Stats = stats.Clone();
            Hp = Stats.maxHp;
            Mp = Stats.maxMp;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false; // 이동은 코드가 맡는다
            SetupAgent();
            Play("Idle", true);
            AnyInitialized?.Invoke(this);
        }

        void SetupAgent()
        {
            // 길찾기 지도 위의 가장 가까운 곳으로 옮긴 뒤 에이전트를 붙인다 (지도 밖에서 붙이면 경고가 난다)
            if (!NavMesh.SamplePosition(transform.position, out var hit, 5f, NavMesh.AllAreas)) return;
            transform.position = hit.position;
            agent = GetComponent<NavMeshAgent>();
            if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
            agent.enabled = true;
            agent.Warp(hit.position);
            agent.speed = Stats.moveSpeed;
            agent.acceleration = 60f;
            agent.angularSpeed = 0f;
            agent.updateRotation = false; // 몸 돌리기는 FaceTowards 가 맡는다
            agent.autoBraking = false;
            agent.stoppingDistance = 0f;
            agent.radius = Mathf.Clamp(Stats.height * 0.22f, 0.25f, 0.5f);
            agent.height = Stats.height;
            agent.baseOffset = 0f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            // 숫자가 작을수록 우선 (몬스터가 플레이어를 밀지 못하게)
            agent.avoidancePriority = GetComponent<PlayerAutoHunt>() != null ? 10 : 50;
        }

        void LateUpdate()
        {
            // 이번 프레임에 이동 명령이 없었으면 그 자리에 선다
            if (AgentReady && lastMoveFrame != Time.frameCount && agent.hasPath)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
                lastDestination.x = float.NaN;
            }
        }

        /// <summary>HP 회복 (물약 등). 최대 HP를 넘지 않는다.</summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Hp = Mathf.Min(Stats.maxHp, Hp + amount);
        }

        /// <summary>HP·MP를 가득 채운다 (레벨업 등).</summary>
        public void RestoreFullHp()
        {
            if (IsDead) return;
            Hp = Stats.maxHp;
            Mp = Stats.maxMp;
        }

        /// <summary>MP 사용 (스킬). 모자라면 false.</summary>
        public bool UseMp(float amount)
        {
            if (IsDead || Mp < amount) return false;
            Mp -= amount;
            return true;
        }

        void Update()
        {
            if (Stats == null || IsDead) return;
            if (Stats.hpRegen > 0f) Hp = Mathf.Min(Stats.maxHp, Hp + Stats.hpRegen * Time.deltaTime);
            if (Stats.mpRegen > 0f) Mp = Mathf.Min(Stats.maxMp, Mp + Stats.mpRegen * Time.deltaTime);
        }

        // ---------- 애니메이션 ----------

        public void Play(string state, bool restart = false)
        {
            if (animator == null) return;
            if (!restart && currentState == state) return;
            currentState = state;
            animator.speed = state == AttackState ? AttackSpeed : 1f;
            if (restart) animator.Play(state, 0, 0f);
            else animator.CrossFadeInFixedTime(state, 0.12f);
        }

        // ---------- 이동 ----------

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public void FaceTowards(Vector3 point)
        {
            var dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            var look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, TurnSpeed * Time.deltaTime);
        }

        public void MoveTowards(Vector3 point)
        {
            lastMoveFrame = Time.frameCount;
            if (AgentReady)
            {
                agent.speed = Stats.moveSpeed;
                // 목적지가 거의 그대로면 길을 다시 계산하지 않는다
                if (float.IsNaN(lastDestination.x) || (lastDestination - point).sqrMagnitude > 0.04f)
                {
                    agent.SetDestination(point);
                    lastDestination = point;
                }
                // 길이 꺾이는 다음 지점을 바라본다
                var next = agent.hasPath ? agent.steeringTarget : point;
                FaceTowards(next);
            }
            else
            {
                point.y = transform.position.y;
                FaceTowards(point);
                transform.position = Vector3.MoveTowards(transform.position, point, Stats.moveSpeed * Time.deltaTime);
            }
            Play("Move");
        }

        // ---------- 전투 ----------

        public void Attack(Unit target)
        {
            if (!CanAttack || target == null) return;
            nextAttackTime = Time.time + AttackInterval / AttackSpeed;
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackRoutine(target));
        }

        IEnumerator AttackRoutine(Unit target)
        {
            float speed = AttackSpeed; // 공격 하나는 시작할 때의 속도로 끝까지
            var hitTimes = HitTimes; // 공격 도중 무기를 바꿔도 이번 공격은 처음 것으로
            Play(AttackState, true);
            lockUntil = Time.time + AttackDuration / speed;
            float start = Time.time;
            foreach (var t in hitTimes)
            {
                while (Time.time - start < t / speed) yield return null;
                if (IsDead) yield break;
                // 공격하는 사이 대상이 조금 멀어져도 맞도록 여유를 둔다
                if (target != null && !target.IsDead &&
                    FlatDistance(transform.position, target.transform.position) <= Stats.attackRange + 0.8f)
                {
                    target.TakeDamage(AttackPower, this);
                }
            }
            attackRoutine = null;
        }

        public void TakeDamage(float amount, Unit from)
        {
            if (IsDead) return;
            Hp = Mathf.Max(0f, Hp - amount);
            Damaged?.Invoke(this, from, amount);
            AnyDamaged?.Invoke(this, from, amount);
            if (Hp <= 0f)
            {
                Die(from);
                return;
            }
            if (!Stats.playHitReaction) return; // 피해만 받고 하던 행동 계속
            bool attacking = attackRoutine != null;
            if (attacking && !Stats.hitInterruptsAttack) return; // 공격 중엔 맞아도 계속 공격
            if (attacking)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }
            Play("Hit", true);
            lockUntil = Time.time + HitLockSeconds;
        }

        void Die(Unit killer)
        {
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = null;
            lockUntil = float.MaxValue;
            Play("Die", true);
            // 시체가 길을 막지 않게
            if (agent != null) agent.enabled = false;
            Died?.Invoke(this);
            AnyDied?.Invoke(this, killer);
        }
    }
}

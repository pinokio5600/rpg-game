using System;
using System.Collections;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>
    /// 캐릭터·몬스터 공통: HP, 이동, 공격, 피격, 사망, 애니메이션 재생.
    /// 무엇을 할지는 PlayerAutoHunt / MonsterAI 가 정하고, 이 클래스는 실제로 하는 일만 맡는다.
    /// Animator 상태 이름: Idle, Move, Attack, Hit, Die
    /// </summary>
    public class Unit : MonoBehaviour
    {
        const float HitLockSeconds = 0.45f;
        const float TurnSpeed = 720f; // 도/초

        public UnitStats Stats { get; private set; }
        public float Hp { get; private set; }
        public bool IsDead => Stats != null && Hp <= 0f;
        public bool IsBusy => Time.time < lockUntil;
        public bool CanAttack => !IsDead && !IsBusy && Time.time >= nextAttackTime;
        /// <summary>공격 주기 안(다음 공격 전까지). 이때는 대기 동작으로 바꾸지 않고 공격 자세를 유지한다.</summary>
        public bool InAttackCycle => Time.time < nextAttackTime;

        /// <summary>물약·스킬 등으로 바뀌는 추가 공격 속도 배율 (1 = 효과 없음, 1.3 = 30% 빠름).</summary>
        public float AttackSpeedBonus { get; set; } = 1f;

        /// <summary>최종 공격 속도 = 기본(데이터) x 추가 배율. 동작 재생 속도·공격 간격·타격 시점에 모두 적용.</summary>
        public float AttackSpeed => Mathf.Max(0.1f, (Stats.attackSpeed > 0f ? Stats.attackSpeed : 1f) * AttackSpeedBonus);

        public event Action<Unit> Died;
        public event Action<Unit, Unit, float> Damaged; // (맞은 쪽, 때린 쪽, 피해)

        Animator animator;
        string currentState;
        float lockUntil;
        float nextAttackTime;
        Coroutine attackRoutine;

        public void Init(UnitStats stats)
        {
            Stats = stats;
            Hp = stats.maxHp;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false; // 이동은 코드가 맡는다
            Play("Idle", true);
        }

        void Update()
        {
            if (Stats == null || IsDead) return;
            if (Stats.hpRegen > 0f) Hp = Mathf.Min(Stats.maxHp, Hp + Stats.hpRegen * Time.deltaTime);
        }

        // ---------- 애니메이션 ----------

        public void Play(string state, bool restart = false)
        {
            if (animator == null) return;
            if (!restart && currentState == state) return;
            currentState = state;
            animator.speed = state == "Attack" ? AttackSpeed : 1f;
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
            point.y = transform.position.y;
            FaceTowards(point);
            transform.position = Vector3.MoveTowards(transform.position, point, Stats.moveSpeed * Time.deltaTime);
            Play("Move");
        }

        // ---------- 전투 ----------

        public void Attack(Unit target)
        {
            if (!CanAttack || target == null) return;
            nextAttackTime = Time.time + Stats.attackInterval / AttackSpeed;
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackRoutine(target));
        }

        IEnumerator AttackRoutine(Unit target)
        {
            float speed = AttackSpeed; // 공격 하나는 시작할 때의 속도로 끝까지
            Play("Attack", true);
            lockUntil = Time.time + Stats.attackDuration / speed;
            float start = Time.time;
            foreach (var t in Stats.hitTimes)
            {
                while (Time.time - start < t / speed) yield return null;
                if (IsDead) yield break;
                // 공격하는 사이 대상이 조금 멀어져도 맞도록 여유를 둔다
                if (target != null && !target.IsDead &&
                    FlatDistance(transform.position, target.transform.position) <= Stats.attackRange + 0.8f)
                {
                    target.TakeDamage(Stats.attack, this);
                }
            }
            attackRoutine = null;
        }

        public void TakeDamage(float amount, Unit from)
        {
            if (IsDead) return;
            Hp = Mathf.Max(0f, Hp - amount);
            Damaged?.Invoke(this, from, amount);
            if (Hp <= 0f)
            {
                Die();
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

        void Die()
        {
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = null;
            lockUntil = float.MaxValue;
            Play("Die", true);
            Died?.Invoke(this);
        }
    }
}

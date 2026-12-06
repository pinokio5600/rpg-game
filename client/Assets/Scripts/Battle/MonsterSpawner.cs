using System.Collections;
using Rpg.Data;
using UnityEngine;

namespace Rpg.Battle
{
    /// <summary>몬스터를 정해진 수만큼 놓고, 죽으면 시체를 치운 뒤 다시 나타나게 한다.</summary>
    public class MonsterSpawner : MonoBehaviour
    {
        public GameObject monsterPrefab;
        public Transform player;

        SpawnSettings spawn;
        UnitStats stats;

        void Start()
        {
            var data = GameData.Load();
            spawn = data.spawn;
            stats = data.FindMonster(spawn.monsterId);
            if (stats == null)
            {
                Debug.LogError($"units.json 에 몬스터 '{spawn.monsterId}' 가 없습니다.");
                return;
            }
            for (int i = 0; i < spawn.count; i++) Spawn();
        }

        void Spawn()
        {
            var pos = RandomPoint();
            var go = Instantiate(monsterPrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            var unit = go.GetComponent<Unit>();
            unit.Init(stats);
            unit.Died += u => StartCoroutine(Respawn(u));
        }

        IEnumerator Respawn(Unit dead)
        {
            yield return new WaitForSeconds(spawn.corpseSeconds);
            Destroy(dead.gameObject);
            yield return new WaitForSeconds(stats.respawnSeconds);
            Spawn();
        }

        Vector3 RandomPoint()
        {
            var center = transform.position;
            for (int i = 0; i < 20; i++)
            {
                var c = Random.insideUnitCircle * spawn.radius;
                var p = center + new Vector3(c.x, 0f, c.y);
                if (player == null || Unit.FlatDistance(p, player.position) >= spawn.minDistanceFromPlayer) return p;
            }
            return center + new Vector3(spawn.radius, 0f, 0f);
        }
    }
}

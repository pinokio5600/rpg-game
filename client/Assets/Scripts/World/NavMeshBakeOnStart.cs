using Unity.AI.Navigation;
using UnityEngine;

namespace Rpg.World
{
    /// <summary>
    /// 게임 시작 때 길찾기 지도(NavMesh)를 만든다. 캐릭터보다 먼저 실행되도록 순서를 앞당긴다.
    /// 사냥터 정도 크기면 순식간이라, 지도 파일을 저장해 두지 않고 매번 새로 만든다.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshBakeOnStart : MonoBehaviour
    {
        void Awake() => GetComponent<NavMeshSurface>().BuildNavMesh();
    }
}

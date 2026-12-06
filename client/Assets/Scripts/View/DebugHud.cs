using Rpg.Battle;
using UnityEngine;
using UnityEngine.AI;

namespace Rpg.View
{
    /// <summary>
    /// 바닥 터치 이동. (상태 표시는 PlayerStatusUI, 자동사냥 버튼은 AutoHuntButton)
    /// IMGUI 로 받는 이유: 버튼 위 터치는 UiBlockers 로 걸러 내고 나머지만 이동으로 쓴다.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public PlayerAutoHunt player;
        void OnGUI()
        {
            if (player == null || player.Self.Stats == null) return;
            // 화면 버튼이 아닌 곳을 누르면 그 자리로 이동
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0) TapToMove(e);
        }

        void TapToMove(Event e)
        {
            var cam = Camera.main;
            if (cam == null || player.Self.IsDead) return;
            var screen = new Vector2(e.mousePosition.x, Screen.height - e.mousePosition.y); // GUI 좌표는 위가 0
            if (UiBlockers.Contains(screen)) return; // 가방·AUTO 버튼 등을 누른 것
            if (!Physics.Raycast(cam.ScreenPointToRay(screen), out var hit, 500f)) return;
            if (!NavMesh.SamplePosition(hit.point, out var nav, 2f, NavMesh.AllAreas)) return;
            player.MoveTo(nav.position);
            e.Use();
        }
    }
}

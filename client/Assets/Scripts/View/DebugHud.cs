using Rpg.Battle;
using UnityEngine;
using UnityEngine.AI;

namespace Rpg.View
{
    /// <summary>
    /// 임시 화면 표시 (HP, 처치 수, 자동사냥 켜고 끄기) + 터치 이동. 4주차에 제대로 된 UI로 교체.
    /// 터치 이동을 여기서 받는 이유: 버튼을 누른 터치는 버튼이 먼저 가져가서, 바닥 이동과 겹치지 않는다.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public PlayerAutoHunt player;
        GUIStyle style;
        PlayerProgress progress;

        void Start() => progress = player != null ? player.GetComponent<PlayerProgress>() : null;

        void OnGUI()
        {
            if (player == null || player.Self.Stats == null) return;
            float scale = Screen.height / 720f;
            style ??= new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.RoundToInt(22 * scale);
            style.normal.textColor = Color.white;

            var self = player.Self;
            GUI.Label(new Rect(16 * scale, 12 * scale, 600 * scale, 40 * scale),
                $"{(progress != null ? $"Lv {progress.Level}    " : "")}HP {Mathf.CeilToInt(self.Hp)} / {self.Stats.maxHp}    ATK {self.Stats.attack}    Kills {player.Kills}", style);

            var btn = new GUIStyle(GUI.skin.button) { fontSize = style.fontSize };
            if (GUI.Button(new Rect(16 * scale, 56 * scale, 220 * scale, 56 * scale),
                    player.autoHunt ? "AUTO: ON" : "AUTO: OFF", btn))
            {
                player.autoHunt = !player.autoHunt;
            }

            // 버튼이 아닌 곳을 누르면 그 자리로 이동
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0) TapToMove(e);
        }

        void TapToMove(Event e)
        {
            var cam = Camera.main;
            if (cam == null || player.Self.IsDead) return;
            var screen = new Vector2(e.mousePosition.x, Screen.height - e.mousePosition.y); // GUI 좌표는 위가 0
            if (InventoryUI.IsScreenPointOverUI(screen)) return; // 가방 버튼·창을 누른 것
            if (!Physics.Raycast(cam.ScreenPointToRay(screen), out var hit, 500f)) return;
            if (!NavMesh.SamplePosition(hit.point, out var nav, 2f, NavMesh.AllAreas)) return;
            player.MoveTo(nav.position);
            e.Use();
        }
    }
}

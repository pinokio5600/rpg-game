using Rpg.Battle;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>임시 화면 표시 (HP, 처치 수, 자동사냥 켜고 끄기). 4주차에 제대로 된 UI로 교체.</summary>
    public class DebugHud : MonoBehaviour
    {
        public PlayerAutoHunt player;
        GUIStyle style;

        void OnGUI()
        {
            if (player == null || player.Self.Stats == null) return;
            float scale = Screen.height / 720f;
            style ??= new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.RoundToInt(22 * scale);
            style.normal.textColor = Color.white;

            var self = player.Self;
            GUI.Label(new Rect(16 * scale, 12 * scale, 600 * scale, 40 * scale),
                $"HP {Mathf.CeilToInt(self.Hp)} / {self.Stats.maxHp}    Kills {player.Kills}", style);

            var btn = new GUIStyle(GUI.skin.button) { fontSize = style.fontSize };
            if (GUI.Button(new Rect(16 * scale, 56 * scale, 220 * scale, 56 * scale),
                    player.autoHunt ? "AUTO: ON" : "AUTO: OFF", btn))
            {
                player.autoHunt = !player.autoHunt;
            }
        }
    }
}

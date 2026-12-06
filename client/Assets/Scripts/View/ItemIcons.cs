using System.Collections.Generic;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>
    /// 아이템 아이콘: Resources/Icons/{아이템 id}.png 가 있으면 그 그림, 없으면 null (UI가 색 네모로 대신 표시).
    /// 그림 파일만 넣으면 바로 바뀌도록, 그림 형식(Sprite/일반 텍스처) 어느 쪽으로 가져와도 읽는다.
    /// </summary>
    public static class ItemIcons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (cache.TryGetValue(itemId, out var sprite)) return sprite;

            var path = "Icons/" + itemId;
            sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            cache[itemId] = sprite; // 없으면 null 도 기억해 매번 찾지 않게
            return sprite;
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear(); // 플레이 중 아이콘을 추가했으면 다음 플레이에 반영
#endif
    }
}

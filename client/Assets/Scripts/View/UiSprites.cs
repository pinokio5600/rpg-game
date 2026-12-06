using System.Collections.Generic;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>
    /// 코드로 그리는 단순 UI 그림 (그림 파일 없이): 부드러운 원, 꼬리가 흐려지는 고리(회전 효과용).
    /// </summary>
    public static class UiSprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>가장자리가 부드러운 꽉 찬 원.</summary>
        public static Sprite Circle(int size = 128) =>
            Get($"circle{size}", size, (x, y, r) => Inside(r, 1f));

        /// <summary>얇은 고리 (안쪽 반지름 비율 inner ~ 1).</summary>
        public static Sprite Ring(float inner = 0.86f, int size = 128) =>
            Get($"ring{size}_{inner}", size, (x, y, r) => Inside(r, 1f) * Outside(r, inner));

        /// <summary>
        /// 혜성처럼 한쪽은 진하고 꼬리로 갈수록 흐려지는 고리. 돌리면 빛이 빙빙 도는 효과.
        /// sweep: 꼬리 길이(0~1, 고리 한 바퀴 기준)
        /// </summary>
        public static Sprite Comet(float inner = 0.8f, float sweep = 0.6f, int size = 128) =>
            Get($"comet{size}_{inner}_{sweep}", size, (x, y, r) =>
            {
                float ring = Inside(r, 1f) * Outside(r, inner);
                // 머리 = 위쪽(12시), 시계 반대 방향으로 꼬리
                float angle = Mathf.Atan2(x, y) / (2f * Mathf.PI); // -0.5 ~ 0.5, 위가 0
                if (angle < 0f) angle += 1f;                         // 0 ~ 1, 시계 방향으로 증가
                float tail = 1f - angle;                             // 머리 바로 뒤가 1
                float a = tail < 1f - sweep ? 0f : Mathf.InverseLerp(1f - sweep, 1f, tail);
                return ring * a * a;
            });

        // 반지름 r 이 limit 안쪽이면 1, 바깥이면 0 (경계는 부드럽게)
        static float Inside(float r, float limit) => Mathf.Clamp01((limit - r) / 0.03f);
        // 반지름 r 이 limit 바깥이면 1, 안쪽이면 0
        static float Outside(float r, float limit) => Mathf.Clamp01((r - limit) / 0.03f);

        delegate float Shape(float x, float y, float r);

        static Sprite Get(string key, int size, Shape alpha)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2f - 1f;
                float y = (j + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(x * x + y * y);
                px[j * size + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y, r)) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }
    }
}

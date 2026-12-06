using System.Collections.Generic;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>
    /// 화면 버튼·창 영역 목록. 이 영역을 누르면 바닥 터치 이동을 하지 않는다.
    /// 버튼을 만드는 쪽이 Register 하고, 터치 이동(DebugHud)이 Contains 로 확인한다.
    /// </summary>
    public static class UiBlockers
    {
        static readonly List<RectTransform> rects = new List<RectTransform>();

        public static void Register(RectTransform rt)
        {
            if (rt != null && !rects.Contains(rt)) rects.Add(rt);
        }

        public static void Unregister(RectTransform rt) => rects.Remove(rt);

        public static bool Contains(Vector2 screenPos)
        {
            for (int i = rects.Count - 1; i >= 0; i--)
            {
                var rt = rects[i];
                if (rt == null)
                {
                    rects.RemoveAt(i);
                    continue;
                }
                if (rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos))
                    return true;
            }
            return false;
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetList() => rects.Clear();
#endif
    }
}

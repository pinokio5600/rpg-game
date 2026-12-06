using Rpg.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 왼쪽 위 상태창: 레벨 동그라미 + 오른쪽에 [공격력·공속] / HP바 / MP바.
    /// </summary>
    public class PlayerStatusUI : MonoBehaviour
    {
        public Vector2 origin = new Vector2(16f, -14f);   // 왼쪽 위 기준
        public float circleSize = 80f;
        public float barWidth = 270f;
        public Color hpColor = new Color(0.78f, 0.12f, 0.12f);
        public Color mpColor = new Color(0.2f, 0.42f, 0.9f);
        public Color barBack = new Color(0f, 0f, 0f, 0.6f);
        public Color levelRing = new Color(1f, 0.8f, 0.3f);

        PlayerAutoHunt hunter;
        PlayerProgress progress;
        Font font;
        Text levelText, statText, hpText, mpText;
        RectTransform hpFill, mpFill;
        // 바뀔 때만 글자를 다시 만든다 (매 프레임 문자열 만들기 방지)
        int shownLevel = -1, shownHp = -1, shownMaxHp = -1, shownMp = -1, shownMaxMp = -1;
        float shownAtk = -1f, shownSpd = -1f;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void Start()
        {
            hunter = FindAnyObjectByType<PlayerAutoHunt>();
            progress = FindAnyObjectByType<PlayerProgress>();
        }

        void Build()
        {
            var go = new GameObject("StatusCanvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            var root = Rect("Status", go.transform, origin, new Vector2(circleSize + 10f + barWidth, circleSize));

            // 오른쪽: 공격력·공속 / HP / MP (동그라미 뒤에서 시작해 이어 붙은 느낌)
            float x = circleSize - 8f;
            statText = Label("Stats", root, new Vector2(x + 16f, -4f), new Vector2(barWidth, 22f), 17, TextAnchor.MiddleLeft);
            hpFill = Bar("Hp", root, new Vector2(x, -28f), new Vector2(barWidth, 22f), hpColor, out hpText, 15);
            mpFill = Bar("Mp", root, new Vector2(x, -53f), new Vector2(barWidth * 0.85f, 15f), mpColor, out mpText, 12);

            // 레벨 동그라미 (바 위에 겹쳐 그린다)
            var circle = Rect("Level", root, Vector2.zero, new Vector2(circleSize, circleSize));
            Img(circle, UiSprites.Circle(), new Color(0.07f, 0.07f, 0.09f, 0.95f));
            var ring = Rect("Ring", circle, Vector2.zero, new Vector2(circleSize, circleSize));
            Img(ring, UiSprites.Ring(0.88f), levelRing);
            var lv = Label("Lv", circle, new Vector2(0f, -12f), new Vector2(circleSize, 18f), 14, TextAnchor.MiddleCenter);
            lv.text = "Lv";
            lv.color = new Color(1f, 0.85f, 0.45f, 0.9f);
            levelText = Label("LevelNum", circle, new Vector2(0f, -26f), new Vector2(circleSize, 42f), 34, TextAnchor.MiddleCenter);
            levelText.color = Color.white;
        }

        void Update()
        {
            if (hunter == null || hunter.Self.Stats == null) return;
            var u = hunter.Self;

            int level = progress != null ? progress.Level : 1;
            if (level != shownLevel)
            {
                shownLevel = level;
                levelText.text = level.ToString();
            }

            float atk = u.AttackPower, spd = u.AttackSpeed;
            if (!Mathf.Approximately(atk, shownAtk) || !Mathf.Approximately(spd, shownSpd))
            {
                shownAtk = atk;
                shownSpd = spd;
                statText.text = $"공격력 {atk:0}     공속 {spd:0.00}";
            }

            SetBar(hpFill, hpText, u.Hp, u.Stats.maxHp, ref shownHp, ref shownMaxHp);
            SetBar(mpFill, mpText, u.Mp, u.Stats.maxMp, ref shownMp, ref shownMaxMp);
        }

        static void SetBar(RectTransform fill, Text text, float value, float max, ref int shown, ref int shownMax)
        {
            fill.anchorMax = new Vector2(max > 0f ? Mathf.Clamp01(value / max) : 0f, 1f);
            int v = Mathf.CeilToInt(value), m = Mathf.RoundToInt(max);
            if (v == shown && m == shownMax) return;
            shown = v;
            shownMax = m;
            text.text = $"{v} / {m}";
        }

        // ---------- UI 도우미 ----------

        /// <summary>부모 왼쪽 위 기준 pos 에 size 크기.</summary>
        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text Label(string name, Transform parent, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var rt = Rect(name, parent, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        /// <summary>배경 + 채움 + 가운데 숫자. 채움의 anchorMax.x 를 비율로 바꾼다.</summary>
        RectTransform Bar(string name, Transform parent, Vector2 pos, Vector2 size, Color color, out Text text, int fontSize)
        {
            var back = Rect(name + "Bar", parent, pos, size);
            Img(back, null, barBack);
            var fill = Rect("Fill", back, Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);
            Img(fill, null, color);
            // 숫자는 동그라미에 가리지 않게 바 오른쪽 부분 가운데
            text = Label(name + "Text", back, new Vector2(16f, 0f), new Vector2(size.x - 16f, size.y), fontSize, TextAnchor.MiddleCenter);
            return fill;
        }
    }
}

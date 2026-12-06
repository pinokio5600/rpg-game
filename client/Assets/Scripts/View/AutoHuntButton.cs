using Rpg.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 자동사냥 켜고 끄기 버튼 (오른쪽 아래, 가방 버튼 왼쪽). 동그라미 안에 AUTO 글자만.
    /// 켜지면 금색이 되고, 꼬리 달린 빛 고리가 버튼 둘레를 빙빙 돈다.
    /// </summary>
    public class AutoHuntButton : MonoBehaviour
    {
        public float size = 84f;
        public Vector2 position = new Vector2(-20f - 84f - 14f, 28f); // 오른쪽 아래 기준 (가방 버튼 왼쪽)
        public float spinSpeed = 220f;                                // 도/초

        public Color offBack = new Color(0.08f, 0.08f, 0.1f, 0.85f);
        public Color offText = new Color(0.75f, 0.75f, 0.78f);
        public Color onBack = new Color(0.22f, 0.15f, 0.04f, 0.92f);
        public Color onText = new Color(1f, 0.86f, 0.35f);
        public Color onGlow = new Color(1f, 0.75f, 0.2f);

        PlayerAutoHunt hunter;
        RectTransform button, spinner;
        Image back, ring, comet;
        Text label;
        bool shownOn;
        float pulse;

        void Awake() => Build();

        void Start()
        {
            hunter = FindAnyObjectByType<PlayerAutoHunt>();
            Apply(hunter != null && hunter.autoHunt, true);
        }

        void OnDestroy() => UiBlockers.Unregister(button);

        void Build()
        {
            var go = new GameObject("AutoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            button = NewRect("AutoButton", go.transform);
            button.anchorMin = button.anchorMax = new Vector2(1f, 0f);
            button.pivot = new Vector2(1f, 0f);
            button.sizeDelta = new Vector2(size, size);
            button.anchoredPosition = position;

            back = button.gameObject.AddComponent<Image>();
            back.sprite = UiSprites.Circle();
            var btn = button.gameObject.AddComponent<Button>();
            btn.targetGraphic = back;
            btn.onClick.AddListener(Toggle);

            // 테두리 (꺼짐: 흐린 회색, 켜짐: 금색)
            ring = NewImage("Ring", button, UiSprites.Ring(0.9f), 0f);
            // 빙빙 도는 빛 (켜졌을 때만)
            spinner = NewRect("Spinner", button);
            Stretch(spinner, -4f);
            comet = spinner.gameObject.AddComponent<Image>();
            comet.sprite = UiSprites.Comet(0.82f, 0.55f);
            comet.raycastTarget = false;

            var textRt = NewRect("Label", button);
            Stretch(textRt, 0f);
            label = textRt.gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = "AUTO";
            label.fontSize = 20;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var outline = textRt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f);

            UiBlockers.Register(button);
        }

        void Toggle()
        {
            if (hunter == null) hunter = FindAnyObjectByType<PlayerAutoHunt>();
            if (hunter == null) return;
            hunter.autoHunt = !hunter.autoHunt;
        }

        void Update()
        {
            bool on = hunter != null && hunter.autoHunt;
            if (on != shownOn) Apply(on, false);
            if (!on) return;

            // 빛이 돌고, 테두리가 살짝 숨 쉬듯 밝아졌다 어두워짐
            spinner.Rotate(0f, 0f, spinSpeed * Time.unscaledDeltaTime);
            pulse += Time.unscaledDeltaTime;
            var c = onGlow;
            c.a = 0.55f + 0.25f * Mathf.Sin(pulse * 4f);
            ring.color = c;
        }

        void Apply(bool on, bool force)
        {
            if (!force && on == shownOn) return;
            shownOn = on;
            back.color = on ? onBack : offBack;
            label.color = on ? onText : offText;
            ring.color = on ? onGlow : new Color(1f, 1f, 1f, 0.18f);
            comet.enabled = on;
            comet.color = onGlow;
            if (!on) spinner.localRotation = Quaternion.identity;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static Image NewImage(string name, RectTransform parent, Sprite sprite, float inset)
        {
            var rt = NewRect(name, parent);
            Stretch(rt, inset);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }
    }
}

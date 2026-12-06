using Rpg.Data;
using Rpg.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 물약 칸 (오른쪽 아래, AUTO 버튼 왼쪽): 아이콘 + 남은 개수.
    /// 누르면 한 병 마시고, 오른쪽 위 [A] 로 자동 사용을 켜고 끈다. 마신 뒤 대기 시간은 둥근 그림자로 표시.
    /// </summary>
    public class PotionSlotUI : MonoBehaviour
    {
        public float size = 72f;
        public Vector2 position = new Vector2(-20f - 84f - 14f - 84f - 16f, 34f); // 오른쪽 아래 기준
        public Color slotBack = new Color(0.08f, 0.08f, 0.1f, 0.85f);
        public Color autoOff = new Color(0.2f, 0.2f, 0.24f, 0.95f);
        public Color autoOn = new Color(1f, 0.78f, 0.25f, 1f);

        PotionAutoUse potion;
        PlayerInventory inventory;
        RectTransform slot, badge;
        Image icon, cooldown, badgeBack;
        Text count, badgeText, fallback;
        int shownCount = -1;

        void Awake() => Build();

        void Start()
        {
            potion = FindAnyObjectByType<PotionAutoUse>();
            inventory = FindAnyObjectByType<PlayerInventory>();
            if (potion == null || inventory == null)
            {
                gameObject.SetActive(false);
                return;
            }
            var def = ItemDatabase.Get(potion.ItemId);
            var sprite = ItemIcons.Get(potion.ItemId);
            icon.sprite = sprite;
            icon.color = sprite != null ? Color.white : def != null ? def.UiColor : Color.gray;
            fallback.text = sprite == null && def != null ? def.displayName.Replace(" ", "").Substring(0, 2) : "";
            potion.Changed += RefreshBadge;
            inventory.Changed += RefreshCount;
            RefreshBadge();
            RefreshCount();
        }

        void OnDestroy()
        {
            if (potion != null) potion.Changed -= RefreshBadge;
            if (inventory != null) inventory.Changed -= RefreshCount;
            UiBlockers.Unregister(slot);
            UiBlockers.Unregister(badge);
        }

        void Update()
        {
            if (potion == null) return;
            float r = potion.CooldownRatio;
            cooldown.enabled = r > 0f;
            cooldown.fillAmount = r;
        }

        void RefreshCount()
        {
            int n = inventory.CountOf(potion.ItemId);
            if (n == shownCount) return;
            shownCount = n;
            count.text = n.ToString();
            icon.color = new Color(icon.color.r, icon.color.g, icon.color.b, n > 0 ? 1f : 0.35f); // 없으면 흐리게
        }

        void RefreshBadge()
        {
            bool on = potion.AutoEnabled;
            badgeBack.color = on ? autoOn : autoOff;
            badgeText.color = on ? new Color(0.2f, 0.12f, 0f) : new Color(0.75f, 0.75f, 0.78f);
        }

        // ---------- 화면 만들기 ----------

        void Build()
        {
            var go = new GameObject("PotionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 칸
            slot = NewRect("PotionSlot", go.transform);
            slot.anchorMin = slot.anchorMax = new Vector2(1f, 0f);
            slot.pivot = new Vector2(1f, 0f);
            slot.sizeDelta = new Vector2(size, size);
            slot.anchoredPosition = position;
            var back = slot.gameObject.AddComponent<Image>();
            back.color = slotBack;
            var btn = slot.gameObject.AddComponent<Button>();
            btn.targetGraphic = back;
            btn.onClick.AddListener(() => potion?.DrinkNow());

            var iconRt = NewRect("Icon", slot);
            Stretch(iconRt, 6f);
            icon = iconRt.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            fallback = NewText("Fallback", slot, font, 16, TextAnchor.MiddleCenter);

            // 대기 시간: 위에서부터 시계 방향으로 줄어드는 어두운 그림자
            var cdRt = NewRect("Cooldown", slot);
            Stretch(cdRt, 0f);
            cooldown = cdRt.gameObject.AddComponent<Image>();
            cooldown.sprite = UiSprites.Circle(); // Filled 는 그림이 있어야 동작
            cooldown.color = new Color(0f, 0f, 0f, 0.6f);
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = false;
            cooldown.raycastTarget = false;
            cooldown.enabled = false;

            count = NewText("Count", slot, font, 16, TextAnchor.LowerRight);
            ((RectTransform)count.transform).offsetMax = new Vector2(-4f, 0f);
            ((RectTransform)count.transform).offsetMin = new Vector2(0f, 2f);

            // 자동 사용 [A] (칸 오른쪽 위에 걸쳐서)
            badge = NewRect("AutoBadge", slot);
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.sizeDelta = new Vector2(30f, 30f);
            badge.anchoredPosition = new Vector2(-4f, -4f);
            badgeBack = badge.gameObject.AddComponent<Image>();
            badgeBack.sprite = UiSprites.Circle();
            var bbtn = badge.gameObject.AddComponent<Button>();
            bbtn.targetGraphic = badgeBack;
            bbtn.onClick.AddListener(() => potion?.SetAuto(!potion.AutoEnabled));
            badgeText = NewText("A", badge, font, 15, TextAnchor.MiddleCenter);
            badgeText.text = "A";
            badgeText.GetComponent<Outline>().enabled = false;

            UiBlockers.Register(slot);
            UiBlockers.Register(badge);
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

        static Text NewText(string name, Transform parent, Font font, int size, TextAnchor align)
        {
            var rt = NewRect(name, parent);
            Stretch(rt, 0f);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.9f);
            o.effectDistance = new Vector2(1f, -1f);
            return t;
        }
    }
}

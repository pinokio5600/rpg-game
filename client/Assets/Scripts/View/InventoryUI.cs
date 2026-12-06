using System.Collections.Generic;
using Rpg.Data;
using Rpg.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 가방 화면: 오른쪽 아래 [가방] 버튼 → 오른쪽에 장비 칸, 가방 칸, 골드, 선택한 아이템 설명과 [사용/착용/해제] 버튼.
    /// 아이콘은 Resources/Icons/{아이템 id}.png 그림을 쓰고, 그림이 없으면 아이템 색 네모 + 이름 앞 두 글자로 표시한다.
    /// UI는 실행 중에 코드로 만든다 (4주차 UI 정리 때 프리팹으로 옮길 수 있음).
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        const int Columns = 6;
        const float SlotSize = 64f;
        const float Gap = 6f;
        const float Pad = 16f;

        static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.92f);
        static readonly Color SlotColor = new Color(1f, 1f, 1f, 0.08f);
        static readonly Color SlotSelectedColor = new Color(1f, 0.85f, 0.3f, 0.45f);
        static readonly Color ButtonColor = new Color(0.22f, 0.22f, 0.26f, 0.95f);
        static readonly Color EquipSlotColor = new Color(0.45f, 0.6f, 1f, 0.15f);

        static InventoryUI instance;

        PlayerInventory inventory;
        Font font;
        RectTransform bagButton, panel;
        Text goldText, countText, detailName, detailDesc;
        GameObject actionButton;
        Text actionLabel;
        readonly List<SlotView> slots = new List<SlotView>();
        readonly Dictionary<string, SlotView> equipViews = new Dictionary<string, SlotView>();
        int selected = -1;          // 선택한 가방 칸
        string selectedEquip;       // 또는 선택한 장비 칸

        class SlotView
        {
            public Image back, icon;
            public Text label, count;
        }

        /// <summary>이 화면 좌표가 가방 UI 위인지 (그 자리를 눌러도 캐릭터가 움직이지 않게).</summary>
        public static bool IsScreenPointOverUI(Vector2 screenPos)
        {
            if (instance == null) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(instance.bagButton, screenPos)) return true;
            return instance.panel.gameObject.activeSelf &&
                   RectTransformUtility.RectangleContainsScreenPoint(instance.panel, screenPos);
        }

        void Awake()
        {
            instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
        }

        void Start()
        {
            inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory == null)
            {
                gameObject.SetActive(false);
                return;
            }
            inventory.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= Refresh;
            if (instance == this) instance = null;
        }

        /// <summary>버튼을 누르려면 EventSystem 이 있어야 한다. 이 프로젝트는 새 Input System 만 쓰므로 그 입력 모듈로.</summary>
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ---------- 화면 만들기 ----------

        void BuildCanvas()
        {
            var go = new GameObject("InventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // 전투 표시(HP바 등)보다 위
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            // [가방] 버튼: 오른쪽 아래 (경험치 바 위)
            bagButton = NewRect("BagButton", go.transform);
            SetAnchor(bagButton, new Vector2(1f, 0f), new Vector2(1f, 0f));
            bagButton.sizeDelta = new Vector2(84f, 84f);
            bagButton.anchoredPosition = new Vector2(-20f, 28f);
            var bagLabel = MakeButton(bagButton, "가방", 22, Toggle);
            var bagIcon = LoadSprite("UI/bag");
            if (bagIcon != null)
            {
                // 그림이 있으면 글자 대신 그림 (Resources/UI/bag.png, tools/blender/make_ui_icons.py 로 생성)
                bagLabel.gameObject.SetActive(false);
                var iconRt = NewRect("Icon", bagButton);
                Stretch(iconRt, 6f);
                var img = AddImage(iconRt, Color.white);
                img.sprite = bagIcon;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            // 가방 창: 오른쪽 가운데
            int rows = Mathf.CeilToInt(30 / (float)Columns);
            float gridW = Columns * SlotSize + (Columns - 1) * Gap;
            float gridH = rows * SlotSize + (rows - 1) * Gap;
            const float headerH = 44f, detailH = 96f;
            const float equipH = SlotSize + 14f; // 장비 칸 줄
            panel = NewRect("BagPanel", go.transform);
            SetAnchor(panel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            panel.sizeDelta = new Vector2(gridW + Pad * 2, headerH + equipH + gridH + detailH + Pad * 2);
            panel.anchoredPosition = new Vector2(-20f, 46f); // 아래 [가방] 버튼과 겹치지 않게
            AddImage(panel, PanelColor);

            // 머리: 제목, 칸 수, 골드, 닫기
            var title = NewText("Title", panel, "가방", 22, TextAnchor.MiddleLeft, Color.white);
            Place(title.rectTransform, Pad, Pad, 80f, headerH - 8f);
            countText = NewText("Count", panel, "", 16, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.6f));
            Place(countText.rectTransform, Pad + 70f, Pad, 80f, headerH - 8f);
            goldText = NewText("Gold", panel, "", 18, TextAnchor.MiddleRight, new Color(1f, 0.82f, 0.3f));
            Place(goldText.rectTransform, Pad + gridW - 220f - 44f, Pad, 210f, headerH - 8f);
            var close = NewRect("Close", panel);
            Place(close, Pad + gridW - 36f, Pad + 2f, 36f, 32f);
            MakeButton(close, "X", 18, Close);

            // 장비 칸 줄: [무기] ...
            for (int i = 0; i < EquipSlots.All.Length; i++)
            {
                string slotName = EquipSlots.All[i];
                float x = Pad + i * (SlotSize + 60f);
                var cap = NewText("EquipLabel", panel, EquipSlots.DisplayName(slotName), 15, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.7f));
                Place(cap.rectTransform, x, Pad + headerH, 50f, SlotSize);
                var box = NewRect("Equip_" + slotName, panel);
                Place(box, x + 44f, Pad + headerH, SlotSize, SlotSize);
                equipViews[slotName] = MakeSlot(box, EquipSlotColor, () => SelectEquip(slotName));
            }

            // 가방 칸
            float gridTop = Pad + headerH + equipH;
            for (int i = 0; i < 30; i++)
            {
                int index = i;
                var slot = NewRect("Slot" + i, panel);
                Place(slot, Pad + (i % Columns) * (SlotSize + Gap), gridTop + (i / Columns) * (SlotSize + Gap), SlotSize, SlotSize);
                slots.Add(MakeSlot(slot, SlotColor, () => Select(index)));
            }

            // 아래: 선택한 아이템 설명 + [사용/착용/해제]
            float detailTop = gridTop + gridH + 10f;
            detailName = NewText("DetailName", panel, "", 19, TextAnchor.UpperLeft, Color.white);
            Place(detailName.rectTransform, Pad, detailTop, gridW - 110f, 28f);
            detailDesc = NewText("DetailDesc", panel, "", 15, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.75f));
            detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(detailDesc.rectTransform, Pad, detailTop + 30f, gridW - 110f, detailH - 36f);
            var action = NewRect("Action", panel);
            Place(action, Pad + gridW - 96f, detailTop + 8f, 96f, 52f);
            actionLabel = MakeButton(action, "사용", 20, DoAction);
            actionButton = action.gameObject;

            panel.gameObject.SetActive(false);
        }

        // ---------- 동작 ----------

        void Toggle()
        {
            bool open = !panel.gameObject.activeSelf;
            panel.gameObject.SetActive(open);
            if (open) Refresh();
        }

        void Close() => panel.gameObject.SetActive(false);

        void Select(int index)
        {
            selected = inventory != null && index < inventory.Items.Count ? index : -1;
            selectedEquip = null;
            Refresh();
        }

        void SelectEquip(string slot)
        {
            selected = -1;
            selectedEquip = inventory != null && inventory.GetEquipped(slot) != null ? slot : null;
            Refresh();
        }

        /// <summary>선택한 것에 따라: 소모품 사용 / 장비 착용 / 낀 장비 해제.</summary>
        void DoAction()
        {
            if (inventory == null) return;
            if (selectedEquip != null)
            {
                if (inventory.Unequip(selectedEquip)) selectedEquip = null;
                Refresh();
                return;
            }
            if (selected < 0 || selected >= inventory.Items.Count) return;
            var def = ItemDatabase.Get(inventory.Items[selected].itemId);
            if (def == null) return;
            if (def.IsConsumable) inventory.Use(def.id);
            else if (def.IsEquipment && inventory.Equip(selected))
            {
                // 착용하면 가방에서 빠지므로 장비 칸을 선택 상태로
                selected = -1;
                selectedEquip = def.slot;
                Refresh();
            }
        }

        void Refresh()
        {
            if (inventory == null) return;
            var items = inventory.Items;
            if (selected >= items.Count) selected = -1;
            if (selectedEquip != null && inventory.GetEquipped(selectedEquip) == null) selectedEquip = null;

            goldText.text = $"골드 {inventory.Gold:N0}";
            countText.text = $"{items.Count} / {inventory.capacity}";

            for (int i = 0; i < slots.Count; i++)
            {
                bool has = i < items.Count;
                ShowItem(slots[i], has ? ItemDatabase.Get(items[i].itemId) : null, has ? items[i].count : 0,
                         i == selected ? SlotSelectedColor : SlotColor);
            }
            foreach (var kv in equipViews)
            {
                ShowItem(kv.Value, ItemDatabase.Get(inventory.GetEquipped(kv.Key)), 1,
                         kv.Key == selectedEquip ? SlotSelectedColor : EquipSlotColor);
            }

            ItemDef sel = selectedEquip != null ? ItemDatabase.Get(inventory.GetEquipped(selectedEquip))
                        : selected >= 0 ? ItemDatabase.Get(items[selected].itemId) : null;
            detailName.text = sel != null ? (selectedEquip != null ? $"{sel.displayName}  (착용 중)" : sel.displayName) : "";
            detailDesc.text = sel != null ? Describe(sel) : "아이템을 눌러 설명을 봅니다";

            string action = sel == null ? null
                          : selectedEquip != null ? "해제"
                          : sel.IsEquipment ? "착용"
                          : sel.IsConsumable ? "사용" : null;
            actionButton.SetActive(action != null);
            if (action != null) actionLabel.text = action;
        }

        /// <summary>설명 + 효과 수치.</summary>
        static string Describe(ItemDef def)
        {
            var text = def.description;
            if (def.attackBonus != 0f) text += $"\n공격력 +{def.attackBonus:0.#}";
            if (def.healAmount > 0f) text += $"\nHP 회복 {def.healAmount:0.#}";
            if (def.IsEquipment) text += $"   [{EquipSlots.DisplayName(def.slot)}]";
            return text;
        }

        void ShowItem(SlotView v, ItemDef def, int count, Color back)
        {
            v.back.color = back;
            var sprite = def != null ? ItemIcons.Get(def.id) : null;
            v.icon.enabled = def != null;
            v.icon.sprite = sprite;
            v.icon.preserveAspect = sprite != null;
            v.icon.color = sprite != null ? Color.white : def != null ? def.UiColor : Color.clear;
            v.label.text = def != null && sprite == null ? Short(def.displayName) : "";
            v.count.text = def != null && count > 1 ? count.ToString() : "";
        }

        SlotView MakeSlot(RectTransform slot, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var view = new SlotView { back = AddImage(slot, color) };
            var btn = slot.gameObject.AddComponent<Button>();
            btn.targetGraphic = view.back;
            btn.onClick.AddListener(onClick);

            var icon = NewRect("Icon", slot);
            Stretch(icon, 8f);
            view.icon = AddImage(icon, Color.white);
            view.icon.raycastTarget = false;
            view.label = NewText("Label", slot, "", 15, TextAnchor.MiddleCenter, Color.white);
            Stretch(view.label.rectTransform, 2f);
            view.count = NewText("Count", slot, "", 14, TextAnchor.LowerRight, Color.white);
            Stretch(view.count.rectTransform, 4f);
            return view;
        }

        /// <summary>Sprite 로 가져왔든 일반 텍스처로 가져왔든 그림을 읽는다.</summary>
        static Sprite LoadSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
        }

        static string Short(string name)
        {
            name = name.Replace(" ", "");
            return name.Length <= 2 ? name : name.Substring(0, 2);
        }

        // ---------- UI 도우미 ----------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void SetAnchor(RectTransform rt, Vector2 anchor, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
        }

        /// <summary>부모의 왼쪽 위 기준 (x, y)에 크기 (w, h)로 놓는다.</summary>
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static Image AddImage(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text NewText(string name, Transform parent, string value, int size, TextAnchor align, Color color)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = value;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        Text MakeButton(RectTransform rt, string label, int size, UnityEngine.Events.UnityAction onClick)
        {
            var img = AddImage(rt, ButtonColor);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var t = NewText("Label", rt, label, size, TextAnchor.MiddleCenter, Color.white);
            Stretch(t.rectTransform, 0f);
            return t;
        }
    }
}

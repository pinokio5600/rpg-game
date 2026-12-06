using System.Collections.Generic;
using Rpg.Battle;
using Rpg.Data;
using Rpg.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 전투 화면 표시: 머리 위 HP바, 떠오르는 데미지 숫자, 아래쪽 경험치 바, 경험치·레벨업 글자.
    /// 화면 위에 그리는 UI(Canvas)를 실행 중에 만들고, 매 프레임 3D 위치를 화면 좌표로 바꿔 따라가게 한다.
    /// </summary>
    [DefaultExecutionOrder(100)] // 카메라가 움직인 뒤에 위치를 잡아야 흔들리지 않는다
    public class CombatUI : MonoBehaviour
    {
        [Header("HP바")]
        public Vector2 barSize = new Vector2(90f, 11f);
        public float barHeadroom = 0.35f;              // 머리 위 여백(m)
        public bool showMonsterBarOnlyWhenDamaged = true; // 몬스터는 맞은 뒤부터 표시
        public Color playerColor = new Color(0.30f, 0.85f, 0.35f);
        public Color monsterColor = new Color(0.90f, 0.22f, 0.20f);
        public Color barBackColor = new Color(0f, 0f, 0f, 0.65f);

        [Header("대상 이름 (지금 싸우는 몬스터만)")]
        public int nameFontSize = 18;
        public Color nameColor = new Color(1f, 0.92f, 0.8f);

        [Header("데미지 숫자")]
        public int fontSize = 30;
        public float numberLifetime = 0.9f;
        public float numberRise = 1.2f;                 // 떠오르는 높이(m)
        public Color dealtColor = Color.white;          // 플레이어가 준 피해
        public Color takenColor = new Color(1f, 0.35f, 0.3f); // 플레이어가 받은 피해

        [Header("경험치·레벨")]
        public float expBarHeight = 16f;
        public Color expColor = new Color(0.95f, 0.78f, 0.25f);
        public Color expGainColor = new Color(1f, 0.85f, 0.35f);
        public Color levelUpColor = new Color(1f, 0.9f, 0.3f);
        public Color goldColor = new Color(1f, 0.8f, 0.2f);
        public Color noticeColor = Color.white;
        public Color healColor = new Color(0.4f, 1f, 0.45f);

        class Bar
        {
            public Unit unit;
            public RectTransform root;
            public RectTransform fill;
            public bool isPlayer;
        }

        class Number
        {
            public Text text;
            public Vector3 worldPos;
            public float age;
            public float sideDrift;
            public float lifetime;
            public float rise;
            public float scale;
        }

        Canvas canvas;
        Camera cam;
        Font font;
        readonly List<Bar> bars = new List<Bar>();
        readonly List<Number> numbers = new List<Number>();
        readonly Stack<Text> numberPool = new Stack<Text>();

        PlayerProgress progress;
        PlayerAutoHunt hunter;
        PlayerInventory inventory;
        int popupFrame = -1, popupIndex; // 같은 순간에 뜨는 글자들을 위로 쌓기
        Text targetName;
        RectTransform expFill;
        Text expText;
        int shownLevel = -1, shownExp = -1;

        void Awake()
        {
            var go = new GameObject("CombatCanvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10; // 디버그 버튼보다 아래
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f; // 가로 화면 기준 높이에 맞춤
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildExpBar();
            BuildTargetName();
        }

        void Start()
        {
            hunter = FindAnyObjectByType<PlayerAutoHunt>();
            inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory != null)
            {
                inventory.GoldGained += OnGoldGained;
                inventory.ItemGained += OnItemGained;
                inventory.Notice += OnNotice;
                inventory.ItemUsed += OnItemUsed;
            }
            progress = FindAnyObjectByType<PlayerProgress>();
            if (progress != null)
            {
                progress.ExpGained += OnExpGained;
                progress.LeveledUp += OnLeveledUp;
            }
            else
            {
                expFill.parent.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.GoldGained -= OnGoldGained;
                inventory.ItemGained -= OnItemGained;
                inventory.Notice -= OnNotice;
                inventory.ItemUsed -= OnItemUsed;
            }
            if (progress == null) return;
            progress.ExpGained -= OnExpGained;
            progress.LeveledUp -= OnLeveledUp;
        }

        void OnEnable()
        {
            Unit.AnyInitialized += OnUnitInitialized;
            Unit.AnyDamaged += OnUnitDamaged;
        }

        void OnDisable()
        {
            Unit.AnyInitialized -= OnUnitInitialized;
            Unit.AnyDamaged -= OnUnitDamaged;
        }

        // ---------- HP바 ----------

        void OnUnitInitialized(Unit unit)
        {
            bool isPlayer = unit.GetComponent<PlayerAutoHunt>() != null;

            var root = NewRect("HpBar", canvas.transform, barSize);
            root.gameObject.AddComponent<Image>().color = barBackColor;
            root.GetComponent<Image>().raycastTarget = false;

            // 안쪽 채움: 오른쪽 끝(anchorMax.x)을 HP 비율로 줄인다
            var fill = NewRect("Fill", root, Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(1.5f, 1.5f);
            fill.offsetMax = new Vector2(-1.5f, -1.5f);
            var img = fill.gameObject.AddComponent<Image>();
            img.color = isPlayer ? playerColor : monsterColor;
            img.raycastTarget = false;

            bars.Add(new Bar { unit = unit, root = root, fill = fill, isPlayer = isPlayer });
        }

        void UpdateBars()
        {
            for (int i = bars.Count - 1; i >= 0; i--)
            {
                var b = bars[i];
                if (b.unit == null) // 시체가 치워짐
                {
                    Destroy(b.root.gameObject);
                    bars.RemoveAt(i);
                    continue;
                }

                var u = b.unit;
                bool isTarget = hunter != null && hunter.Target == u;
                bool visible = !u.IsDead &&
                               (b.isPlayer || isTarget || !showMonsterBarOnlyWhenDamaged || u.Hp < u.Stats.maxHp);
                if (visible)
                {
                    var head = u.transform.position + Vector3.up * (u.Stats.height + barHeadroom);
                    var sp = cam.WorldToScreenPoint(head);
                    visible = sp.z > 0f;
                    if (visible) b.root.position = sp;
                }
                if (b.root.gameObject.activeSelf != visible) b.root.gameObject.SetActive(visible);
                if (!visible) continue;

                b.fill.anchorMax = new Vector2(Mathf.Clamp01(u.Hp / u.Stats.maxHp), 1f);
            }
        }

        // ---------- 대상 이름 ----------

        void BuildTargetName()
        {
            var rt = NewRect("TargetName", canvas.transform, new Vector2(240f, 30f));
            rt.pivot = new Vector2(0.5f, 0f); // 아래쪽 가운데를 HP바 위에 붙인다
            targetName = rt.gameObject.AddComponent<Text>();
            targetName.font = font;
            targetName.fontSize = nameFontSize;
            targetName.fontStyle = FontStyle.Bold;
            targetName.alignment = TextAnchor.LowerCenter;
            targetName.horizontalOverflow = HorizontalWrapMode.Overflow;
            targetName.color = nameColor;
            targetName.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            rt.gameObject.SetActive(false);
        }

        /// <summary>자동사냥이 노리는 몬스터 하나만 HP바 바로 위에 이름을 띄운다.</summary>
        void UpdateTargetName()
        {
            var target = hunter != null ? hunter.Target : null;
            bool visible = target != null && !target.IsDead && target.Stats != null;
            if (visible)
            {
                var head = target.transform.position + Vector3.up * (target.Stats.height + barHeadroom);
                var sp = cam.WorldToScreenPoint(head);
                visible = sp.z > 0f;
                if (visible)
                {
                    // HP바 높이 절반 + 여백 만큼 위로 (화면 크기에 따라 UI 배율 반영)
                    sp.y += (barSize.y * 0.5f + 2f) * canvas.scaleFactor;
                    targetName.rectTransform.position = sp;
                    var label = string.IsNullOrEmpty(target.Stats.displayName) ? target.Stats.id : target.Stats.displayName;
                    if (targetName.text != label) targetName.text = label;
                }
            }
            if (targetName.gameObject.activeSelf != visible) targetName.gameObject.SetActive(visible);
        }

        // ---------- 데미지 숫자 ----------

        void OnUnitDamaged(Unit victim, Unit from, float amount)
        {
            bool playerHurt = victim.GetComponent<PlayerAutoHunt>() != null;
            // HP바보다 위에서 시작해 바를 가리지 않게. 옆으로 조금씩 흩어 연속으로 맞아도 겹치지 않게
            PopText(victim.transform.position + Vector3.up * (victim.Stats.height + barHeadroom + 0.45f),
                    Mathf.RoundToInt(amount).ToString(), playerHurt ? takenColor : dealtColor,
                    1f, numberLifetime, numberRise, Random.Range(-0.35f, 0.35f));
        }

        void PopText(Vector3 worldPos, string message, Color color, float scale, float lifetime, float rise, float drift)
        {
            var text = numberPool.Count > 0 ? numberPool.Pop() : NewNumberText();
            text.gameObject.SetActive(true);
            text.transform.SetAsLastSibling(); // HP바보다 앞에 그리기
            text.text = message;
            text.color = color;
            numbers.Add(new Number
            {
                text = text, worldPos = worldPos, sideDrift = drift,
                lifetime = lifetime, rise = rise, scale = scale,
            });
        }

        // ---------- 경험치·레벨 ----------

        void OnExpGained(int amount) => PlayerPopup($"+{amount} EXP", expGainColor);
        void OnGoldGained(int amount) => PlayerPopup($"+{amount} 골드", goldColor);
        void OnItemGained(ItemDef def, int count) => PlayerPopup($"{def.displayName} +{count}", Color.Lerp(def.UiColor, Color.white, 0.35f));
        void OnNotice(string message) => PlayerPopup(message, noticeColor);

        /// <summary>물약을 마시면 몸 위에 초록 회복 숫자.</summary>
        void OnItemUsed(ItemDef def)
        {
            if (def.healAmount <= 0f || hunter == null) return;
            var u = hunter.Self;
            PopText(u.transform.position + Vector3.up * (u.Stats.height * 0.75f), $"+{def.healAmount:0}", healColor,
                    1f, numberLifetime, numberRise, Random.Range(-0.2f, 0.2f));
        }

        /// <summary>플레이어 머리 위에 작은 글자. 같은 프레임에 여러 개면 한 줄씩 위로 쌓는다.</summary>
        void PlayerPopup(string message, Color color)
        {
            var player = hunter != null ? hunter.transform : progress != null ? progress.transform : null;
            if (player == null) return;
            if (popupFrame != Time.frameCount)
            {
                popupFrame = Time.frameCount;
                popupIndex = 0;
            }
            var pos = player.position + Vector3.up * (2.1f + popupIndex * 0.38f);
            popupIndex++;
            PopText(pos, message, color, 0.7f, 1.4f, 0.8f, 0f);
        }

        void OnLeveledUp(int level)
        {
            var p = progress.transform.position;
            PopText(p + Vector3.up * 2.4f, $"LEVEL UP!  Lv {level}", levelUpColor, 1.5f, 2.2f, 1.0f, 0f);
        }

        /// <summary>화면 맨 아래 가로로 긴 경험치 바와 "Lv 3  45.20%" 글자.</summary>
        void BuildExpBar()
        {
            var root = NewRect("ExpBar", canvas.transform, Vector2.zero);
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(0f, expBarHeight);
            root.anchoredPosition = Vector2.zero;
            var back = root.gameObject.AddComponent<Image>();
            back.color = barBackColor;
            back.raycastTarget = false;

            expFill = NewRect("Fill", root, Vector2.zero);
            expFill.anchorMin = Vector2.zero;
            expFill.anchorMax = new Vector2(0f, 1f);
            expFill.offsetMin = new Vector2(0f, 2f);
            expFill.offsetMax = new Vector2(0f, -2f);
            var img = expFill.gameObject.AddComponent<Image>();
            img.color = expColor;
            img.raycastTarget = false;

            var textRt = NewRect("Text", root, Vector2.zero);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = textRt.offsetMax = Vector2.zero;
            expText = textRt.gameObject.AddComponent<Text>();
            expText.font = font;
            expText.fontSize = Mathf.RoundToInt(expBarHeight - 3f);
            expText.fontStyle = FontStyle.Bold;
            expText.alignment = TextAnchor.MiddleCenter;
            expText.color = Color.white;
            expText.raycastTarget = false;
            var outline = textRt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        void UpdateExpBar()
        {
            if (progress == null) return;
            if (progress.Level == shownLevel && progress.Exp == shownExp) return; // 바뀔 때만 다시 그림
            shownLevel = progress.Level;
            shownExp = progress.Exp;
            expFill.anchorMax = new Vector2(progress.ExpRatio, 1f);
            expText.text = progress.IsMaxLevel
                ? $"Lv {progress.Level}  MAX"
                : $"Lv {progress.Level}   {progress.ExpRatio * 100f:0.00}%   ({progress.Exp} / {progress.ExpToNext})";
        }

        Text NewNumberText()
        {
            var rt = NewRect("Damage", canvas.transform, new Vector2(160f, 50f));
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; // 긴 글자도 잘리지 않게
            text.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        void UpdateNumbers()
        {
            var camRight = cam.transform.right;
            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                var n = numbers[i];
                n.age += Time.deltaTime;
                float t = n.age / n.lifetime;
                if (t >= 1f)
                {
                    n.text.gameObject.SetActive(false);
                    numberPool.Push(n.text);
                    numbers.RemoveAt(i);
                    continue;
                }

                // 빨리 떠올랐다가 천천히 멈춤
                float rise = n.rise * (1f - (1f - t) * (1f - t));
                var pos = n.worldPos + Vector3.up * rise + camRight * (n.sideDrift * t);
                var sp = cam.WorldToScreenPoint(pos);
                n.text.enabled = sp.z > 0f;
                n.text.rectTransform.position = sp;

                // 처음에 톡 튀어나오고, 마지막 40% 동안 사라짐
                float pop = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
                n.text.rectTransform.localScale = Vector3.one * (pop * n.scale);
                var c = n.text.color;
                c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                n.text.color = c;
            }
        }

        // ---------- ----------

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            UpdateBars();
            UpdateNumbers();
            UpdateTargetName();
            UpdateExpBar();
        }

        static RectTransform NewRect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            return rt;
        }
    }
}

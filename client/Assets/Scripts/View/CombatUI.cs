using System.Collections.Generic;
using Rpg.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Rpg.View
{
    /// <summary>
    /// 전투 화면 표시: 머리 위 HP바, 떠오르는 데미지 숫자.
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

        [Header("데미지 숫자")]
        public int fontSize = 30;
        public float numberLifetime = 0.9f;
        public float numberRise = 1.2f;                 // 떠오르는 높이(m)
        public Color dealtColor = Color.white;          // 플레이어가 준 피해
        public Color takenColor = new Color(1f, 0.35f, 0.3f); // 플레이어가 받은 피해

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
        }

        Canvas canvas;
        Camera cam;
        Font font;
        readonly List<Bar> bars = new List<Bar>();
        readonly List<Number> numbers = new List<Number>();
        readonly Stack<Text> numberPool = new Stack<Text>();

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
                bool visible = !u.IsDead &&
                               (b.isPlayer || !showMonsterBarOnlyWhenDamaged || u.Hp < u.Stats.maxHp);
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

        // ---------- 데미지 숫자 ----------

        void OnUnitDamaged(Unit victim, Unit from, float amount)
        {
            bool playerHurt = victim.GetComponent<PlayerAutoHunt>() != null;
            var text = numberPool.Count > 0 ? numberPool.Pop() : NewNumberText();
            text.gameObject.SetActive(true);
            text.transform.SetAsLastSibling(); // HP바보다 앞에 그리기
            text.text = Mathf.RoundToInt(amount).ToString();
            text.color = playerHurt ? takenColor : dealtColor;

            numbers.Add(new Number
            {
                text = text,
                // HP바보다 위에서 시작해 바를 가리지 않게
                worldPos = victim.transform.position + Vector3.up * (victim.Stats.height + barHeadroom + 0.45f),
                sideDrift = Random.Range(-0.35f, 0.35f), // 연속으로 맞아도 숫자가 겹치지 않게
            });
        }

        Text NewNumberText()
        {
            var rt = NewRect("Damage", canvas.transform, new Vector2(160f, 50f));
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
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
                float t = n.age / numberLifetime;
                if (t >= 1f)
                {
                    n.text.gameObject.SetActive(false);
                    numberPool.Push(n.text);
                    numbers.RemoveAt(i);
                    continue;
                }

                // 빨리 떠올랐다가 천천히 멈춤
                float rise = numberRise * (1f - (1f - t) * (1f - t));
                var pos = n.worldPos + Vector3.up * rise + camRight * (n.sideDrift * t);
                var sp = cam.WorldToScreenPoint(pos);
                n.text.enabled = sp.z > 0f;
                n.text.rectTransform.position = sp;

                // 처음에 톡 튀어나오고, 마지막 40% 동안 사라짐
                float pop = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
                n.text.rectTransform.localScale = Vector3.one * pop;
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

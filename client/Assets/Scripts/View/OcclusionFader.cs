using System.Collections.Generic;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>
    /// 카메라와 플레이어 사이를 가리는 나무·바위를 반투명하게 만든다.
    /// 환경 팩 셰이더는 투명도 조절이 없어서, 가리는 동안만 투명 재질(URP Lit)로 바꿔 끼우고 투명도를 서서히 바꾼다.
    /// 나뭇잎에는 충돌체가 없으므로 물리 판정 대신 화면에 그려지는 범위(bounds)로 가림 여부를 계산한다.
    /// </summary>
    [DefaultExecutionOrder(50)] // 카메라 이동 뒤
    public class OcclusionFader : MonoBehaviour
    {
        public Transform target;
        public string environmentRoot = "Environment";
        [Range(0f, 1f)] public float fadedAlpha = 0.3f;
        public float fadeSpeed = 6f;          // 1초에 투명도 변화량
        public float minObjectHeight = 1.3f;  // 이보다 낮은 풀·돌은 신경 쓰지 않음
        public float sideMargin = 0.5f;       // 몸 옆쪽도 가리면 투명하게 (m)
        public float[] checkHeights = { 0.3f, 1.0f, 1.7f }; // 발·몸·머리
        public bool fadeWhenUnder = true;     // 캐릭터가 나뭇잎 아래에 들어가 있어도 투명하게
        public float underMargin = 0.3f;      // 나뭇잎 가장자리 여유 (m)
        public float underMinHeight = 2.5f;   // 이만큼 키 큰 것(나무)만 '아래' 판정

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        class Entry
        {
            public Renderer renderer;
            public Bounds bounds;
            public Material[] original;
            public Material[] faded;
            public float alpha = 1f;
            public bool swapped;
        }

        readonly List<Entry> entries = new List<Entry>();
        readonly Dictionary<Material, Material> fadedCache = new Dictionary<Material, Material>();
        readonly List<Ray> rays = new List<Ray>();
        readonly List<float> rayLengths = new List<float>();
        MaterialPropertyBlock block;
        Shader litShader;

        void Start()
        {
            block = new MaterialPropertyBlock();
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            var root = GameObject.Find(environmentRoot);
            if (root == null || litShader == null) return;

            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.size.y < minObjectHeight) continue;
                entries.Add(new Entry { renderer = r, bounds = r.bounds, original = r.sharedMaterials });
            }
        }

        void LateUpdate()
        {
            if (target == null || entries.Count == 0) return;
            BuildRays();

            float step = fadeSpeed * Time.deltaTime;
            foreach (var e in entries)
            {
                float goal = Blocks(e.bounds) || IsUnder(e.bounds) ? fadedAlpha : 1f;
                if (Mathf.Approximately(e.alpha, goal) && (e.swapped == goal < 1f)) continue;
                e.alpha = Mathf.MoveTowards(e.alpha, goal, step);
                Apply(e);
            }
        }

        void BuildRays()
        {
            rays.Clear();
            rayLengths.Clear();
            var camPos = transform.position;
            var side = transform.right * sideMargin;
            foreach (var h in checkHeights)
            {
                var p = target.position + Vector3.up * h;
                AddRay(camPos, p);
                AddRay(camPos, p + side);
                AddRay(camPos, p - side);
            }
        }

        void AddRay(Vector3 from, Vector3 to)
        {
            var d = to - from;
            rays.Add(new Ray(from, d));
            rayLengths.Add(d.magnitude);
        }

        /// <summary>캐릭터가 큰 나무의 잎 범위 아래에 있는지 (나무 모델은 줄기·잎이 한 덩어리라 전체 범위로 판정).</summary>
        bool IsUnder(Bounds b)
        {
            if (!fadeWhenUnder || b.size.y < underMinHeight) return false;
            var p = target.position;
            return p.x > b.min.x - underMargin && p.x < b.max.x + underMargin &&
                   p.z > b.min.z - underMargin && p.z < b.max.z + underMargin;
        }

        bool Blocks(Bounds b)
        {
            for (int i = 0; i < rays.Count; i++)
            {
                if (b.IntersectRay(rays[i], out float dist) && dist < rayLengths[i]) return true;
            }
            return false;
        }

        void Apply(Entry e)
        {
            bool needFade = e.alpha < 0.999f;
            if (needFade && !e.swapped)
            {
                e.faded ??= MakeFaded(e.original);
                e.renderer.sharedMaterials = e.faded;
                e.swapped = true;
            }
            else if (!needFade && e.swapped)
            {
                e.renderer.SetPropertyBlock(null);
                e.renderer.sharedMaterials = e.original;
                e.swapped = false;
                return;
            }

            if (e.swapped)
            {
                block.Clear();
                block.SetColor(BaseColorId, new Color(1f, 1f, 1f, e.alpha));
                e.renderer.SetPropertyBlock(block);
            }
        }

        Material[] MakeFaded(Material[] originals)
        {
            var result = new Material[originals.Length];
            for (int i = 0; i < originals.Length; i++) result[i] = GetFaded(originals[i]);
            return result;
        }

        Material GetFaded(Material src)
        {
            if (src == null) return null;
            if (fadedCache.TryGetValue(src, out var m)) return m;

            m = new Material(litShader) { name = src.name + " (Faded)" };
            Texture tex = src.HasProperty("_BaseTexture") ? src.GetTexture("_BaseTexture") : src.mainTexture;
            m.SetTexture("_BaseMap", tex);
            m.SetColor(BaseColorId, Color.white);
            m.SetFloat("_Smoothness", src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : 0f);
            m.SetFloat("_Metallic", 0f);
            // URP Lit 투명 설정
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 1f); // 나무 안쪽 면이 겹쳐 보이지 않게 (캐릭터는 먼저 그려져서 비쳐 보임)
            m.SetFloat("_Cull", 2f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            fadedCache[src] = m;
            return m;
        }

        void OnDestroy()
        {
            foreach (var m in fadedCache.Values) Destroy(m);
        }
    }
}

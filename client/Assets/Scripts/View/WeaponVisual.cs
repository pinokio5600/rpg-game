using Rpg.Data;
using Rpg.Items;
using UnityEngine;

namespace Rpg.View
{
    /// <summary>
    /// 낀 무기를 오른손에 보여 준다.
    /// - Resources/Weapons/{아이템 id}.prefab 이 있으면 그 모델 (기준점 = 손잡이 가운데, 날 = +Y, 크기 = m)
    /// - 없으면 상자 몇 개로 만든 임시 칼(손잡이·코등이·날)
    /// 칼날 방향은 실행 중에 손 뼈 기준으로 계산한다: 손가락 방향에 수직이고 엄지 쪽 = 주먹 쥐었을 때 칼이 나오는 방향.
    /// 방향이 어색하면 Inspector 의 rotationOffset / gripOffset 으로 맞춘다.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class WeaponVisual : MonoBehaviour
    {
        public Vector3 rotationOffset;            // 칼 방향 미세 조정 (도)
        public Vector3 gripOffset = new Vector3(0f, 0f, 0f); // 쥐는 위치 미세 조정 (m, 손 기준)
        [Range(0.3f, 1f)] public float gripAlongFingers = 0.55f; // 손목→검지 뿌리 사이 어디를 쥘지
        public Color bladeColor = new Color(0.62f, 0.6f, 0.56f);
        public Color hiltColor = new Color(0.32f, 0.2f, 0.12f);

        PlayerInventory inventory;
        Transform hand, weaponRoot;
        string shownItem;
        Material bladeMat, hiltMat;

        void Awake() => inventory = GetComponent<PlayerInventory>();

        void OnEnable() => inventory.Changed += Refresh;
        void OnDisable() => inventory.Changed -= Refresh;

        void Start() => Refresh();

        void Refresh()
        {
            var itemId = inventory.GetEquipped("weapon");
            if (itemId == shownItem) return;
            shownItem = itemId;

            if (weaponRoot != null) Destroy(weaponRoot.gameObject);
            weaponRoot = null;
            var def = ItemDatabase.Get(itemId);
            if (def == null) return;

            if (hand == null)
            {
                var animator = GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman) return;
                hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand == null) return;
            }
            Build(def, hand.GetComponentInParent<Animator>());
        }

        void Build(ItemDef def, Animator animator)
        {
            var thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);

            // 손 기준 방향 (손에 붙이므로 동작이 바뀌어도 그대로 따라감)
            Vector3 fingers = index != null ? hand.InverseTransformPoint(index.position) : Vector3.up * 0.1f;
            Vector3 thumbSide = thumb != null ? hand.InverseTransformPoint(thumb.position) : Vector3.right;
            Vector3 bladeDir = Vector3.ProjectOnPlane(thumbSide, fingers.normalized).normalized;
            if (bladeDir.sqrMagnitude < 0.5f) bladeDir = Vector3.right;

            weaponRoot = new GameObject("Weapon_" + def.id).transform;
            weaponRoot.SetParent(hand, false);
            // 캐릭터 크기 조정이 손에 걸려 있으므로 m 단위 값은 손 배율로 나눈다
            float s = Mathf.Max(0.0001f, hand.lossyScale.x);
            weaponRoot.localPosition = fingers * gripAlongFingers + gripOffset / s;
            // 칼의 길이 방향(+Y)을 bladeDir 로, 칼날 폭은 손가락 방향과 나란하게 (날이 주먹 앞쪽을 향함)
            weaponRoot.localRotation = Quaternion.LookRotation(Vector3.Cross(bladeDir, fingers.normalized), bladeDir)
                                       * Quaternion.Euler(rotationOffset);
            weaponRoot.localScale = Vector3.one / s;

            // 아이템 전용 모델이 있으면 그것을 쓴다
            var model = Resources.Load<GameObject>("Weapons/" + def.id);
            if (model != null)
            {
                var go = Instantiate(model, weaponRoot, false);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c); // 터치 이동·길찾기에 걸리지 않게
                return;
            }

            bladeMat ??= MakeMaterial(bladeColor, 0.6f, 0.55f);
            hiltMat ??= MakeMaterial(hiltColor, 0f, 0.2f);
            float blade = def.bladeLength > 0f ? def.bladeLength : 0.5f;

            // 손잡이(주먹 안) → 코등이(엄지 쪽 주먹 끝) → 날
            Box("Grip", new Vector3(0f, 0f, 0f), new Vector3(0.03f, 0.12f, 0.03f), hiltMat);
            Box("Guard", new Vector3(0f, 0.065f, 0f), new Vector3(0.11f, 0.018f, 0.035f), hiltMat);
            Box("Blade", new Vector3(0f, 0.075f + blade * 0.5f, 0f), new Vector3(0.045f, blade, 0.01f), bladeMat);
        }

        void Box(string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>()); // 터치 이동 레이와 길찾기에 걸리지 않게
            go.transform.SetParent(weaponRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static Material MakeMaterial(Color color, float metallic, float smoothness)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        void OnDestroy()
        {
            if (bladeMat != null) Destroy(bladeMat);
            if (hiltMat != null) Destroy(hiltMat);
        }
    }
}

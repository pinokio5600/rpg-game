using System.IO;
using System.Linq;
using Rpg.Battle;
using Rpg.Data;
using Rpg.View;
using Rpg.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rpg.EditorTools
{
    /// <summary>
    /// 메뉴 [RPG > 프로토타입 세팅] 한 번으로:
    ///   1. 캐릭터·모션 FBX를 Humanoid로 설정 (반복 동작은 Loop)
    ///   2. Animator Controller 만들기 (Idle, Move, Attack, Hit, Die)
    ///   3. 프리팹 만들기 (키는 units.json 의 height 에 맞춤)
    ///   4. Prototype 씬 만들기 (바닥, 조명, 쿼터뷰 카메라, 플레이어, 고블린 스포너)
    /// 다시 실행하면 전부 새로 만든다.
    /// </summary>
    public static class PrototypeSetup
    {
        const string ArtRoot = "Assets/Art";
        const string GenRoot = "Assets/Generated";
        const string ScenePath = "Assets/Scenes/Prototype.unity";

        class CharacterDef
        {
            public string name;
            public string model;   // 뼈대가 들어간 모델 FBX
            public string idle, move, attack, hit, die;
            public (string state, string path)[] extraAttacks = new (string, string)[0]; // 무기별 공격 동작
            public string baseColor, normal; // 텍스처 (FBX에 들어 있는 것에 기대지 않고 직접 연결)
        }

        static readonly CharacterDef Adventurer = new CharacterDef
        {
            name = "Adventurer",
            model = ArtRoot + "/Adventurer/Adventurer.fbx",
            idle = ArtRoot + "/Adventurer/Anim/idle.fbx",
            move = ArtRoot + "/Adventurer/Anim/running.fbx",
            attack = ArtRoot + "/Adventurer/Anim/punch.fbx",
            hit = ArtRoot + "/Adventurer/Anim/hit_reaction.fbx",
            die = ArtRoot + "/Adventurer/Anim/dying.fbx",
            extraAttacks = new[] { ("AttackSword", ArtRoot + "/Adventurer/Anim/sword.fbx") },
            baseColor = ArtRoot + "/Adventurer/Textures/Adventurer_BaseColor.png",
            normal = ArtRoot + "/Adventurer/Textures/Adventurer_Normal.png",
        };

        static readonly CharacterDef Goblin = new CharacterDef
        {
            name = "Goblin",
            model = ArtRoot + "/Goblin/Goblin.fbx",
            idle = ArtRoot + "/Goblin/Anim/idle.fbx",
            move = ArtRoot + "/Goblin/Anim/walk.fbx",
            attack = ArtRoot + "/Goblin/Anim/attack.fbx",
            hit = ArtRoot + "/Goblin/Anim/hit_reaction.fbx",
            die = ArtRoot + "/Goblin/Anim/dying.fbx",
            baseColor = ArtRoot + "/Goblin/Textures/Goblin_BaseColor.png",
            normal = ArtRoot + "/Goblin/Textures/Goblin_Normal.png",
        };

        [MenuItem("RPG/프로토타입 세팅")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("프로토타입 세팅", "플레이 모드를 끄고 실행해 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(GenRoot);
            var data = GameData.Load();

            ConfigureCharacter(Adventurer);
            ConfigureCharacter(Goblin);

            var advCtrl = BuildController(Adventurer);
            var gobCtrl = BuildController(Goblin);

            var advPrefab = BuildPrefab(Adventurer, advCtrl, data.player.height, isPlayer: true);
            var gobPrefab = BuildPrefab(Goblin, gobCtrl, data.FindMonster("goblin").height, isPlayer: false);

            BuildScene(advPrefab, gobPrefab);
            Debug.Log("[RPG] 프로토타입 세팅 완료. 플레이(▶)를 눌러 보세요.");
        }

        // ---------- 1. 임포트 설정 ----------

        static void ConfigureCharacter(CharacterDef c)
        {
            SetHumanoid(c.model, loop: true);
            SetHumanoid(c.idle, loop: true);
            SetHumanoid(c.move, loop: true);
            SetHumanoid(c.attack, loop: false);
            SetHumanoid(c.hit, loop: false);
            SetHumanoid(c.die, loop: false);
            foreach (var (_, path) in c.extraAttacks) SetHumanoid(path, loop: false);
        }

        static void SetHumanoid(string path, bool loop)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                Debug.LogError($"[RPG] 파일이 없습니다: {path}");
                return;
            }

            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }

            var clips = imp.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = loop;
                // 회전·높이는 동작 안에 남기고(Bake Into Pose), 앞으로 나가는 이동(XZ)은 코드가 맡는다
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = false;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                Debug.LogWarning($"[RPG] Humanoid 아바타가 제대로 안 만들어졌습니다: {path}");
        }

        static AnimationClip ClipOf(string path)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip == null) Debug.LogError($"[RPG] 애니메이션이 없습니다: {path}");
            return clip;
        }

        // ---------- 2. Animator Controller ----------

        static AnimatorController BuildController(CharacterDef c)
        {
            var path = $"{GenRoot}/{c.name}.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;

            void Add(string state, string clipPath, bool isDefault = false)
            {
                var s = sm.AddState(state);
                s.motion = ClipOf(clipPath);
                if (isDefault) sm.defaultState = s;
            }

            Add("Idle", c.idle, isDefault: true);
            Add("Move", c.move);
            Add("Attack", c.attack);
            Add("Hit", c.hit);
            Add("Die", c.die);
            foreach (var (state, clipPath) in c.extraAttacks) Add(state, clipPath);
            // 상태 전환은 코드(Unit.Play)가 직접 한다. 그래서 화살표(Transition)는 만들지 않는다.
            return ctrl;
        }

        // ---------- 3. 프리팹 ----------

        static GameObject BuildPrefab(CharacterDef c, AnimatorController ctrl, float height, bool isPlayer)
        {
            var root = new GameObject(c.name);
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(c.model);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(c.model).OfType<Avatar>().FirstOrDefault();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var mat = BuildMaterial(c);
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true; // 쓰러질 때 화면 밖으로 판정돼 사라지는 것 방지
                if (mat != null) smr.sharedMaterials = Enumerable.Repeat(mat, smr.sharedMaterials.Length).ToArray();
            }

            // 키를 데이터 값에 맞추고, 발바닥을 바닥(y=0)에 붙인다
            var b = WorldBounds(model);
            float originalHeight = b.size.y;
            if (b.size.y > 0.001f)
            {
                float s = height / b.size.y;
                model.transform.localScale *= s;
                b = WorldBounds(model);
                model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            }

            root.AddComponent<Unit>();
            if (isPlayer)
            {
                root.AddComponent<PlayerAutoHunt>();
                root.AddComponent<PlayerProgress>();
                root.AddComponent<Rpg.Items.PlayerInventory>();
                root.AddComponent<WeaponVisual>();
                root.AddComponent<Rpg.Items.PotionAutoUse>();
                root.AddComponent<Rpg.Save.PlayerSave>();
            }
            else root.AddComponent<MonsterAI>();

            var prefabPath = $"{GenRoot}/{c.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[RPG] {c.name}: 원래 키 {originalHeight:0.###} → {height}m 로 맞춤");
            return prefab;
        }

        // ---------- 사냥터 (Polytope Studio Lowpoly Environment 무료 팩) ----------

        const string EnvRoot = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs";

        // 가운데 싸우는 곳에 놓아도 되는 낮은 것들
        static readonly string[] SmallProps =
        {
            "Plants/PT_Grass_02", "Plants/PT_Grass_02", "Plants/PT_Grass_02", "Plants/PT_Grass_02",
            "Flowers/PT_Poppy_02", "Flowers/PT_Poppy_02", "Mushrooms/PT_Caesars_Mushroom_01",
            "Rocks/PT_River_Rock_Pile_02",
        };

        // 가장자리 숲
        static readonly string[] Trees =
        {
            "Trees/PT_Pine_Tree_03_green", "Trees/PT_Pine_Tree_03_green", "Trees/PT_Pine_Tree_03_green",
            "Trees/PT_Fruit_Tree_01_green", "Trees/PT_Fruit_Tree_01_apples",
            "Trees/PT_Pine_Tree_03_dead", "Trees/PT_Fruit_Tree_01_dead",
        };

        static readonly string[] EdgeProps =
        {
            "Shrubs/PT_Generic_Shrub_01_green", "Shrubs/PT_Generic_Shrub_01_green", "Shrubs/PT_Generic_Shrub_01_dead",
            "Rocks/PT_Generic_Rock_01", "Rocks/PT_Menhir_Rock_02", "Rocks/PT_Ore_Rock_01",
            "Trees/PT_Pine_Tree_03_stump", "Trees/PT_Fruit_Tree_01_logs", "Trees/PT_Pine_Tree_03_logs",
        };

        // 사냥터 안쪽 장애물 (캐릭터가 돌아서 다님)
        static readonly string[] InnerTrees =
        {
            "Trees/PT_Pine_Tree_03_green", "Trees/PT_Fruit_Tree_01_green", "Trees/PT_Fruit_Tree_01_apples",
        };

        static readonly string[] InnerRocks =
        {
            "Rocks/PT_Generic_Rock_01", "Rocks/PT_Menhir_Rock_02", "Shrubs/PT_Generic_Shrub_01_green",
            "Trees/PT_Pine_Tree_03_stump",
        };

        enum Blocker { None, Trunk, Whole }

        static void BuildEnvironment()
        {
            if (!AssetDatabase.IsValidFolder(EnvRoot))
            {
                Debug.LogWarning("[RPG] 환경 팩이 없어 사냥터 꾸미기를 건너뜁니다: " + EnvRoot);
                return;
            }

            var root = new GameObject("Environment").transform;
            root.gameObject.isStatic = true;
            var rng = new System.Random(20261206); // 매번 같은 배치

            const float clearRadius = 12f; // 싸우는 곳 (스포너 반경 10m + 여유)
            const float forestOuter = 34f;

            // 가운데: 풀·꽃·작은 돌
            Scatter(root, SmallProps, 140, 0f, clearRadius + 4f, rng, 0.8f, 1.3f, Blocker.None);
            // 사냥터 안: 드문드문 나무·바위 (플레이어 시작 자리 3m 는 비움)
            Scatter(root, InnerTrees, 9, 3.5f, clearRadius, rng, 0.8f, 1.1f, Blocker.Trunk);
            Scatter(root, InnerRocks, 8, 3f, clearRadius, rng, 0.8f, 1.2f, Blocker.Whole);
            // 숲 경계: 나무 (안쪽은 듬성, 바깥은 빽빽)
            Scatter(root, Trees, 45, clearRadius + 2f, clearRadius + 10f, rng, 0.9f, 1.3f, Blocker.Trunk);
            Scatter(root, Trees, 110, clearRadius + 10f, forestOuter, rng, 0.9f, 1.4f, Blocker.Trunk);
            // 숲 경계: 덤불·큰 바위·그루터기
            Scatter(root, EdgeProps, 70, clearRadius, forestOuter, rng, 0.8f, 1.4f, Blocker.Whole);
            // 숲 바닥 풀
            Scatter(root, SmallProps, 120, clearRadius, forestOuter, rng, 0.8f, 1.5f, Blocker.None);
        }

        static void Scatter(Transform parent, string[] names, int count, float minR, float maxR,
                            System.Random rng, float minScale, float maxScale, Blocker blocker)
        {
            for (int i = 0; i < count; i++)
            {
                var name = names[rng.Next(names.Length)];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvRoot}/{name}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"[RPG] 환경 프리팹 없음: {name}");
                    continue;
                }
                // 고리 모양 영역에 고르게 (면적 기준)
                double t = rng.NextDouble();
                float r = Mathf.Sqrt(Mathf.Lerp(minR * minR, maxR * maxR, (float)t));
                float a = (float)(rng.NextDouble() * Mathf.PI * 2);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                go.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360), 0f);
                go.transform.localScale *= Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
                AddBlocker(go, blocker);
            }
        }

        /// <summary>
        /// 환경 팩 프리팹엔 충돌체가 없어서, 길찾기 지도가 장애물로 인식하도록 원기둥 충돌체를 붙인다.
        /// Trunk: 나무 줄기만 (가지 밑으로는 지나감), Whole: 바위·덤불 전체.
        /// </summary>
        static void AddBlocker(GameObject go, Blocker blocker)
        {
            if (blocker == Blocker.None) return;
            var b = WorldBounds(go);
            float s = Mathf.Max(0.0001f, go.transform.lossyScale.x);
            float worldRadius = blocker == Blocker.Trunk
                ? 0.35f // 줄기 굵기 약 0.35m
                : Mathf.Min(b.extents.x, b.extents.z) * 0.85f;
            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 1; // 세로
            col.radius = worldRadius / s;
            col.height = Mathf.Max(b.size.y, worldRadius * 2f) / s;
            var centerWorld = new Vector3(go.transform.position.x, b.center.y, go.transform.position.z);
            col.center = go.transform.InverseTransformPoint(centerWorld);
        }

        static Material BuildMaterial(CharacterDef c)
        {
            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(c.baseColor);
            if (baseTex == null)
            {
                Debug.LogWarning($"[RPG] 색 텍스처가 없습니다: {c.baseColor}");
                return null;
            }

            // 노멀맵은 Normal map 타입으로 가져와야 제대로 보인다
            if (AssetImporter.GetAtPath(c.normal) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(c.normal);

            var path = $"{GenRoot}/{c.name}.mat";
            AssetDatabase.DeleteAsset(path);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", baseTex);
            mat.SetColor("_BaseColor", Color.white);
            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.15f); // 번들거리지 않게
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------- 4. 씬 ----------

        static void BuildScene(GameObject playerPrefab, GameObject monsterPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 바닥
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 8f); // 80m x 80m
            var groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(0.33f, 0.42f, 0.26f)
            };
            groundMat.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(groundMat, $"{GenRoot}/Ground.mat");
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 조명
            var light = Object.FindAnyObjectByType<Light>();
            if (light != null) light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 사냥터 꾸미기 (나무·바위·풀)
            BuildEnvironment();

            // 길찾기 지도: 바닥과 장애물 충돌체로 게임 시작 때 굽는다
            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            navGo.AddComponent<NavMeshBakeOnStart>();

            // 플레이어
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = Vector3.zero;

            // 몬스터 스포너
            var spawnerGo = new GameObject("MonsterSpawner");
            var spawner = spawnerGo.AddComponent<MonsterSpawner>();
            spawner.monsterPrefab = monsterPrefab;
            spawner.player = player.transform;

            // 카메라
            var cam = Camera.main;
            cam.fieldOfView = 30f;
            cam.farClipPlane = 200f;
            var qv = cam.gameObject.AddComponent<QuarterViewCamera>();
            qv.target = player.transform;
            qv.SnapToTarget();
            // 캐릭터를 가리는 나무·바위는 반투명하게
            cam.gameObject.AddComponent<OcclusionFader>().target = player.transform;

            // 임시 화면 표시
            // 머리 위 HP바, 데미지 숫자
            new GameObject("CombatUI").AddComponent<CombatUI>();
            // 가방 (버튼 + 창)
            new GameObject("InventoryUI").AddComponent<InventoryUI>();
            // 왼쪽 위 상태창 (레벨, 공격력·공속, HP·MP)
            new GameObject("PlayerStatusUI").AddComponent<PlayerStatusUI>();
            // 물약 칸 (AUTO 왼쪽)
            new GameObject("PotionSlotUI").AddComponent<PotionSlotUI>();
            // 자동사냥 버튼 (가방 왼쪽)
            new GameObject("AutoHuntButton").AddComponent<AutoHuntButton>();

            var hud = new GameObject("DebugHud").AddComponent<DebugHud>();
            hud.player = player.GetComponent<PlayerAutoHunt>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}

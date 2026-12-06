using System.IO;
using System.Linq;
using Rpg.Battle;
using Rpg.Data;
using Rpg.View;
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

            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                smr.updateWhenOffscreen = true; // 쓰러질 때 화면 밖으로 판정돼 사라지는 것 방지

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
            if (isPlayer) root.AddComponent<PlayerAutoHunt>();
            else root.AddComponent<MonsterAI>();

            var prefabPath = $"{GenRoot}/{c.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[RPG] {c.name}: 원래 키 {originalHeight:0.###} → {height}m 로 맞춤");
            return prefab;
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

            // 임시 화면 표시
            var hud = new GameObject("DebugHud").AddComponent<DebugHud>();
            hud.player = player.GetComponent<PlayerAutoHunt>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static TruckCamper.EditorTools.BuilderUtil;

namespace TruckCamper.EditorTools
{
    /// <summary>
    /// Меню Tools: собирает всю сцену прототипа одной кнопкой.
    /// Порядок важен: сначала NewScene (она выгружает ассеты), и только потом создаём данные и материалы.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Prototype.unity";

        [MenuItem("Tools/Build Prototype Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            WarnAboutInputHandler();

            // 1. Новая пустая сцена (выгружает ассеты) — только потом создаём данные.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 2. Папки → данные → материалы → сохранить, и лишь затем строим сцену.
            GameDataBuilder.EnsureFolders();
            ResetCache();
            var data = GameDataBuilder.Create();
            GameDataBuilder.CreateSharedMaterials(data);
            AssetDatabase.SaveAssets();

            BuildScene(scene, data);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TruckCamper] Сцена собрана: " + ScenePath + ". Нажмите Play.");
        }

        [MenuItem("Tools/Rebuild All (reset data)")]
        public static void RebuildAll()
        {
            if (!EditorUtility.DisplayDialog("Пересобрать всё",
                    "Будут удалены Assets/Data, Assets/Materials и Assets/Generated (балансные данные вернутся к значениям по умолчанию), затем сцена соберётся заново.",
                    "Пересобрать", "Отмена")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Сначала выгружаем сцену, чтобы не держать ссылки на удаляемые ассеты
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var folder in new[] { "Assets/Data", "Assets/Materials", "Assets/Generated" })
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            AssetDatabase.Refresh();
            ResetCache();
            Build();
        }

        // ---------- Сцена ----------

        private static void BuildScene(Scene scene, GameData d)
        {
            var worldRoot = new GameObject("World").transform;
            var refs = WorldBuilder.Build(d, worldRoot);

            var truckRefs = TruckBuilder.Build(d, refs.truckPos, refs.truckRot);

            // Солнце
            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;
            var cycle = sunGo.AddComponent<DayNightCycle>();
            SetRef(cycle, "sun", sun);

            BuildVolume();

            var player = BuildPlayer(d, refs, out var controller, out var hands, out var interactor);
            var managers = BuildManagers(d, controller, hands, truckRefs, out var placement);
            BuildUi(controller, hands, interactor, truckRefs, placement);
            BuildEventSystem();

            Selection.activeGameObject = player;
        }

        // ---------- Игрок ----------

        private static GameObject BuildPlayer(GameData d, WorldRefs refs, out FirstPersonController controller,
            out PlayerHands hands, out PlayerInteractor interactor)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(refs.playerPos, Quaternion.Euler(0f, refs.playerYaw, 0f));
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.04f;

            controller = player.AddComponent<FirstPersonController>();
            interactor = player.AddComponent<PlayerInteractor>();
            hands = player.AddComponent<PlayerHands>();

            var head = Empty("Head", player.transform, new Vector3(0f, 1.65f, 0f));
            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(head, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 700f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = d.game.daySky;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Точка, в которой видны предметы в руках: справа-внизу-впереди
            var anchor = Empty("HandAnchor", camGo.transform, new Vector3(0.3f, -0.28f, 0.55f));

            SetRef(controller, "head", head);
            SetRef(controller, "playerCamera", cam);
            SetRef(interactor, "hands", hands);
            SetRef(interactor, "controller", controller);
            SetRef(hands, "handAnchor", anchor);
            SetRef(hands, "interactor", interactor);
            SetRef(hands, "controller", controller);
            return player;
        }

        // ---------- Менеджеры ----------

        private static GameObject BuildManagers(GameData d, FirstPersonController controller, PlayerHands hands,
            TruckRefs truck, out PlacementController placement)
        {
            var go = new GameObject("Managers");
            var boot = go.AddComponent<GameBootstrap>();
            SetRef(boot, "settings", d.game);
            SetRef(boot, "catalog", d.catalog);

            go.AddComponent<PlayerInput>();
            go.AddComponent<CursorState>();
            go.AddComponent<WarningCenter>();
            var res = go.AddComponent<ResourceManager>();
            SetRefs(res, "definitions", d.resources);
            go.AddComponent<ModuleSimulator>();

            placement = go.AddComponent<PlacementController>();
            SetRef(placement, "player", controller);

            var save = go.AddComponent<SaveSystem>();
            SetRef(save, "player", controller);
            SetRef(save, "hands", hands);
            SetRef(save, "truck", truck.truck);
            SetRef(save, "cabin", truck.cabin);
            SetRef(save, "electrics", truck.electrics);
            SetRef(save, "placement", placement);
            return go;
        }

        // ---------- UI ----------

        private static void BuildUi(FirstPersonController controller, PlayerHands hands, PlayerInteractor interactor,
            TruckRefs truck, PlacementController placement)
        {
            var go = new GameObject("UI");
            var tablet = go.AddComponent<TabletUI>();
            SetRef(tablet, "placement", placement);
            SetRef(tablet, "controller", controller);
            var pause = go.AddComponent<PauseMenu>();
            var hud = go.AddComponent<Hud>();
            SetRef(hud, "interactor", interactor);
            SetRef(hud, "hands", hands);
            SetRef(hud, "controller", controller);
            SetRef(hud, "cabin", truck.cabin);
            SetRef(hud, "placement", placement);
            SetRef(hud, "tablet", tablet);
            SetRef(hud, "pauseMenu", pause);
        }

        private static void BuildEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        // ---------- Постобработка ----------

        private static void BuildVolume()
        {
            string path = $"{GameDataBuilder.SettingsDir}/GlobalVolumeProfile.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = AddOverride<Bloom>(profile);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.65f);

            var color = AddOverride<ColorAdjustments>(profile);
            color.postExposure.Override(0.1f);
            color.contrast.Override(12f);
            color.saturation.Override(10f);

            var vignette = AddOverride<Vignette>(profile);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.4f);

            var tone = AddOverride<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("GlobalVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var comp = profile.Add<T>(true);
            // Компонент нужно сохранить внутри ассета профиля, иначе он потеряется при перезагрузке
            AssetDatabase.AddObjectToAsset(comp, profile);
            return comp;
        }

        // ---------- Служебное ----------

        private static void RegisterInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Игра использует новую Input System. Если в проекте включена только старая — предупреждаем.</summary>
        private static void WarnAboutInputHandler()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue == 0)
                Debug.LogError("[TruckCamper] В Project Settings → Player → Active Input Handling выбрано «Input Manager (Old)». " +
                               "Выберите «Input System Package (New)» или «Both» и перезапустите редактор.");
        }
    }
}

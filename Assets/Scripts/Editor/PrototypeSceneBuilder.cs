using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace TruckCamper.EditorTools
{
    /// <summary>Tools → Build Prototype Scene: создаёт данные, материалы и всю сцену прототипа.</summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Prototype.unity";
        private const string ModulesDir = "Assets/Data/Modules";
        private const string ResourcesDir = "Assets/Data/Resources";
        private const string StationsDir = "Assets/Data/Stations";
        private const string SettingsDir = "Assets/Data/Settings";
        private const string MaterialsDir = "Assets/Materials";

        private class DataSet
        {
            public List<ResourceDefinition> resources = new List<ResourceDefinition>();
            public List<ModuleDefinition> modules = new List<ModuleDefinition>();
            public List<StationDefinition> stations = new List<StationDefinition>();
            public GameSettings game;
            public TruckSettings truck;
        }

        private class Mats
        {
            public Material ground, road, line, body, cab, glass, wheel, wall, module, ghost, trunk, leaves, pad;
            public Dictionary<StationDefinition, Material> pillars = new Dictionary<StationDefinition, Material>();
            public Dictionary<StationDefinition, Material> pads = new Dictionary<StationDefinition, Material>();
        }

        // ================= Меню =================

        [MenuItem("Tools/Build Prototype Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Prototype", "Выйдите из Play Mode и повторите.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            bool restartNeeded = EnsureInputSystemEnabled();

            // Сначала новая сцена: она выгружает ассеты, поэтому данные создаём уже после неё
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureFolders();
            var data = CreateData();
            var mats = CreateMaterials(data);
            AssetDatabase.SaveAssets();

            BuildScene(data, mats);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[TruckCamper] Сцена собрана: " + ScenePath + ". Нажмите Play.");
            if (restartNeeded)
            {
                EditorUtility.DisplayDialog("Input System",
                    "В Player Settings включён новый Input System (Active Input Handling = Both).\n" +
                    "Unity предложит перезапустить редактор — согласитесь, затем нажмите Play.", "OK");
            }
        }

        [MenuItem("Tools/Build Prototype Scene (reset balance data)")]
        public static void BuildWithReset()
        {
            if (!EditorUtility.DisplayDialog("Сброс данных",
                    "Будут пересозданы ассеты в Assets/Data и Assets/Materials (ваши правки баланса пропадут). Продолжить?",
                    "Да", "Отмена")) return;
            foreach (var dir in new[] { ModulesDir, ResourcesDir, StationsDir, SettingsDir, MaterialsDir })
                AssetDatabase.DeleteAsset(dir);
            Build();
        }

        // ================= Настройка проекта =================

        /// <summary>Скрипты используют новый Input System; если включён только старый ввод — переключаем на Both.</summary>
        private static bool EnsureInputSystemEnabled()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 0) return false; // 0 = только старый
            prop.intValue = 2; // Both
            so.ApplyModifiedProperties();
            return true;
        }

        private static void EnsureFolders()
        {
            foreach (var path in new[] { "Assets/Scenes", "Assets/Data", ModulesDir, ResourcesDir, StationsDir, SettingsDir, MaterialsDir })
            {
                if (AssetDatabase.IsValidFolder(path)) continue;
                int slash = path.LastIndexOf('/');
                AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
            }
        }

        // ================= Данные =================

        private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static DataSet CreateData()
        {
            var d = new DataSet();

            ResourceDefinition Res(string file, ResourceType type, string name, string unit, float max, float start, Color color, int decimals, bool bar = true) =>
                LoadOrCreate<ResourceDefinition>($"{ResourcesDir}/{file}.asset", r =>
                {
                    r.type = type; r.displayName = name; r.unit = unit; r.baseMax = max; r.startValue = start;
                    r.color = color; r.decimals = decimals; r.showBar = bar;
                });

            d.resources.Add(Res("Fuel", ResourceType.Fuel, "Топливо", "л", 50f, 35f, new Color(1f, 0.65f, 0.1f), 1));
            d.resources.Add(Res("Charge", ResourceType.Charge, "Заряд", "кВт·ч", 0f, 0f, new Color(1f, 0.92f, 0.2f), 2));
            d.resources.Add(Res("CleanWater", ResourceType.CleanWater, "Чистая вода", "л", 0f, 0f, new Color(0.3f, 0.7f, 1f), 1));
            d.resources.Add(Res("DirtyWater", ResourceType.DirtyWater, "Грязная вода", "л", 0f, 0f, new Color(0.6f, 0.42f, 0.25f), 1));
            d.resources.Add(Res("Materials", ResourceType.Materials, "Материалы", "", 9999f, 150f, new Color(0.6f, 0.9f, 0.5f), 0, false));

            ModuleDefinition Mod(string file, string name, string desc, Vector2Int size, float cost, Color color, float height, System.Action<ModuleDefinition> extra = null) =>
                LoadOrCreate<ModuleDefinition>($"{ModulesDir}/{file}.asset", m =>
                {
                    m.displayName = name; m.description = desc; m.size = size; m.cost = cost; m.color = color; m.height = height;
                    extra?.Invoke(m);
                });

            var bed = Mod("Bed", "Кровать", "Просто кровать. Ничего не тратит.", new Vector2Int(2, 3), 30f, new Color(0.85f, 0.8f, 0.95f), 0.35f);
            var drain = Mod("DrainTank", "Бак слива", "Принимает грязную воду из раковины.", new Vector2Int(1, 2), 35f, new Color(0.55f, 0.4f, 0.25f), 0.7f,
                m => m.capacityBonus = new[] { new ResourceAmount(ResourceType.DirtyWater, 40f) });
            var sink = Mod("Sink", "Раковина", "Тратит чистую воду, добавляет грязную. Нужен бак слива.", Vector2Int.one, 25f, new Color(0.7f, 0.85f, 0.95f), 0.55f, m =>
            {
                m.consumption = new[] { new ResourceAmount(ResourceType.CleanWater, 0.15f) };
                m.production = new[] { new ResourceAmount(ResourceType.DirtyWater, 0.15f) };
                m.requiredModule = drain;
            });
            var water = Mod("WaterTank", "Бак воды", "Хранит чистую воду.", new Vector2Int(1, 2), 40f, new Color(0.25f, 0.55f, 0.95f), 0.7f,
                m => m.capacityBonus = new[] { new ResourceAmount(ResourceType.CleanWater, 50f) });
            var battery = Mod("Battery", "Аккумулятор", "Хранит заряд.", Vector2Int.one, 50f, new Color(0.95f, 0.85f, 0.2f), 0.5f,
                m => m.capacityBonus = new[] { new ResourceAmount(ResourceType.Charge, 5f) });
            var solar = Mod("SolarPanel", "Солнечная панель", "Даёт заряд днём. Нужен аккумулятор.", new Vector2Int(2, 1), 80f, new Color(0.15f, 0.25f, 0.6f), 0.12f,
                m =>
                {
                    m.production = new[] { new ResourceAmount(ResourceType.Charge, 0.015f) };
                    m.productionScalesWithSunlight = true;
                });
            var stove = Mod("Stove", "Плитка", "Электроплитка: тратит заряд.", Vector2Int.one, 30f, new Color(0.9f, 0.35f, 0.25f), 0.3f,
                m => m.consumption = new[] { new ResourceAmount(ResourceType.Charge, 0.01f) });
            d.modules.AddRange(new[] { bed, sink, water, drain, battery, solar, stove });

            StationDefinition St(string file, string name, StationKind kind, ResourceType res, Color color, System.Action<StationDefinition> extra = null) =>
                LoadOrCreate<StationDefinition>($"{StationsDir}/{file}.asset", s =>
                {
                    s.displayName = name; s.kind = kind; s.resource = res; s.color = color;
                    extra?.Invoke(s);
                });

            d.stations.Add(St("FuelStation", "Заправка", StationKind.Refill, ResourceType.Fuel, new Color(1f, 0.6f, 0.1f), s => { s.ratePerSecond = 6f; s.pricePerUnit = 0.5f; }));
            d.stations.Add(St("ChargeStation", "Зарядка", StationKind.Refill, ResourceType.Charge, new Color(1f, 0.95f, 0.2f), s => { s.ratePerSecond = 0.5f; s.pricePerUnit = 4f; }));
            d.stations.Add(St("WaterPump", "Колонка", StationKind.Refill, ResourceType.CleanWater, new Color(0.3f, 0.7f, 1f), s => { s.ratePerSecond = 8f; s.pricePerUnit = 0.3f; }));
            d.stations.Add(St("DrainSpot", "Слив", StationKind.Drain, ResourceType.DirtyWater, new Color(0.7f, 0.4f, 0.8f)));
            d.stations.Add(St("Junkyard", "Свалка", StationKind.Scavenge, ResourceType.Materials, new Color(0.85f, 0.85f, 0.85f), s => { s.minReward = 20; s.maxReward = 60; s.cooldownSeconds = 60f; }));

            d.game = LoadOrCreate<GameSettings>($"{SettingsDir}/GameSettings.asset", null);
            d.truck = LoadOrCreate<TruckSettings>($"{SettingsDir}/TruckSettings.asset", null);
            return d;
        }

        // ================= Материалы =================

        private static Material Mat(string name, Color color, bool emissive = false, float smoothness = 0.15f)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 1.6f);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material GhostMat()
        {
            string path = $"{MaterialsDir}/ModuleGhost.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            var c = new Color(0.2f, 1f, 0.3f, 0.45f);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            // Прозрачный режим URP Lit
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", 5f);
            m.SetFloat("_DstBlend", 10f);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetShaderPassEnabled("ShadowCaster", false);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Mats CreateMaterials(DataSet data)
        {
            var m = new Mats
            {
                ground = Mat("Ground", new Color(0.32f, 0.5f, 0.28f), false, 0.05f),
                road = Mat("Road", new Color(0.18f, 0.18f, 0.2f), false, 0.05f),
                line = Mat("RoadLine", new Color(0.95f, 0.9f, 0.5f)),
                body = Mat("TruckBody", new Color(0.8f, 0.75f, 0.7f)),
                cab = Mat("TruckCab", new Color(0.8f, 0.2f, 0.15f)),
                glass = Mat("TruckGlass", new Color(0.1f, 0.15f, 0.2f), false, 0.8f),
                wheel = Mat("Wheel", new Color(0.08f, 0.08f, 0.08f)),
                wall = Mat("CargoWall", new Color(0.55f, 0.58f, 0.62f)),
                module = Mat("Module", Color.white),
                trunk = Mat("TreeTrunk", new Color(0.4f, 0.28f, 0.16f)),
                leaves = Mat("TreeLeaves", new Color(0.15f, 0.42f, 0.18f)),
                ghost = GhostMat()
            };
            foreach (var s in data.stations)
            {
                m.pillars[s] = Mat("Pillar_" + s.name, s.color, true);
                m.pads[s] = Mat("Pad_" + s.name, Color.Lerp(s.color, Color.black, 0.5f));
            }

            data.game.moduleMaterial = m.module;
            data.game.ghostMaterial = m.ghost;
            EditorUtility.SetDirty(data.game);
            return m;
        }

        // ================= Сцена =================

        private static void BuildScene(DataSet data, Mats mats)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = data.game.dayAmbient;

            var sun = BuildSun(data);
            BuildWorld(data, mats);
            var truck = BuildTruck(data, mats);
            var follow = BuildCameras(truck, out var buildCam);
            var managers = BuildManagers(data, truck, sun, buildCam, follow);
            BuildUi(truck, managers);

            Selection.activeGameObject = truck.gameObject;
        }

        private static Light BuildSun(DataSet data)
        {
            var go = new GameObject("Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1f, 0.96f, 0.88f);
            var cycle = go.AddComponent<DayNightCycle>();
            SetRef(cycle, "settings", data.game);
            SetRef(cycle, "sun", light);
            go.transform.rotation = Quaternion.Euler(60f, 30f, 0f);
            return light;
        }

        // ---------- Мир ----------

        private static void BuildWorld(DataSet data, Mats mats)
        {
            var world = new GameObject("World").transform;

            // Земля 500×500 (с коллайдером)
            Prim(PrimitiveType.Cube, "Ground", world, new Vector3(0, -0.5f, 0), new Vector3(500, 1, 500), mats.ground, true);

            // Дороги-полосы: крест и кольцо
            var roads = new GameObject("Roads").transform;
            roads.SetParent(world, false);
            Road(roads, mats, new Vector3(0, 0, 0), 400f, true);     // восток-запад
            Road(roads, mats, new Vector3(0, 0, 0), 400f, false);    // север-юг
            Road(roads, mats, new Vector3(170, 0, 0), 350f, false);
            Road(roads, mats, new Vector3(-170, 0, 0), 350f, false);
            Road(roads, mats, new Vector3(0, 0, 170), 350f, true);
            Road(roads, mats, new Vector3(0, 0, -170), 350f, true);

            // Точки на карте
            var stationsRoot = new GameObject("Stations").transform;
            stationsRoot.SetParent(world, false);
            var positions = new Dictionary<string, Vector3>
            {
                { "FuelStation", new Vector3(-150, 0, 0) },
                { "ChargeStation", new Vector3(0, 0, 150) },
                { "WaterPump", new Vector3(170, 0, 120) },
                { "DrainSpot", new Vector3(-170, 0, -150) },
                { "Junkyard", new Vector3(90, 0, 0) }
            };
            var stationPoints = new List<Vector3>();
            foreach (var s in data.stations)
            {
                var pos = positions[s.name];
                stationPoints.Add(pos);
                BuildStation(s, data, mats, stationsRoot, pos);
            }

            // Деревья для ощущения скорости
            var props = new GameObject("Props").transform;
            props.SetParent(world, false);
            Random.InitState(7);
            int placed = 0, tries = 0;
            while (placed < 90 && tries < 1000)
            {
                tries++;
                var p = new Vector3(Random.Range(-235f, 235f), 0, Random.Range(-235f, 235f));
                if (NearRoad(p)) continue;
                bool nearStation = false;
                foreach (var sp in stationPoints)
                    if ((sp - p).sqrMagnitude < 30f * 30f) nearStation = true;
                if (nearStation) continue;
                float h = Random.Range(3f, 6f);
                var tree = new GameObject("Tree").transform;
                tree.SetParent(props, false);
                tree.position = p;
                Prim(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0, h * 0.25f, 0), new Vector3(0.5f, h * 0.25f, 0.5f), mats.trunk, true);
                Prim(PrimitiveType.Sphere, "Leaves", tree, new Vector3(0, h * 0.7f, 0), Vector3.one * h * 0.55f, mats.leaves, false);
                placed++;
            }
        }

        private static bool NearRoad(Vector3 p)
        {
            float x = Mathf.Abs(p.x), z = Mathf.Abs(p.z);
            if (z < 14f && x < 215f) return true;
            if (x < 14f && z < 215f) return true;
            if (Mathf.Abs(x - 170f) < 14f && z < 190f) return true;
            if (Mathf.Abs(z - 170f) < 14f && x < 190f) return true;
            return false;
        }

        private static void Road(Transform parent, Mats mats, Vector3 center, float length, bool alongX)
        {
            var size = alongX ? new Vector3(length, 0.02f, 10f) : new Vector3(10f, 0.02f, length);
            Prim(PrimitiveType.Cube, "Road", parent, center + new Vector3(0, 0.01f, 0), size, mats.road, false);

            // Пунктир по центру
            for (float t = -length / 2f + 6f; t < length / 2f - 4f; t += 12f)
            {
                var pos = center + (alongX ? new Vector3(t, 0.025f, 0) : new Vector3(0, 0.025f, t));
                var dash = alongX ? new Vector3(5f, 0.01f, 0.3f) : new Vector3(0.3f, 0.01f, 5f);
                Prim(PrimitiveType.Cube, "Dash", parent, pos, dash, mats.line, false);
            }
        }

        private static void BuildStation(StationDefinition def, DataSet data, Mats mats, Transform parent, Vector3 pos)
        {
            var go = new GameObject("Station_" + def.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 2; // Ignore Raycast: колёса не цепляются за триггер

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(14f, 8f, 14f);
            box.center = new Vector3(0, 4f, 0);

            Prim(PrimitiveType.Cube, "Pad", go.transform, new Vector3(0, 0.04f, 0), new Vector3(14f, 0.05f, 14f), mats.pads[def], false);
            Prim(PrimitiveType.Cube, "Pillar", go.transform, new Vector3(6f, 7f, 6f), new Vector3(1.2f, 14f, 1.2f), mats.pillars[def], false);
            Prim(PrimitiveType.Cube, "Sign", go.transform, new Vector3(6f, 14.5f, 6f), new Vector3(4f, 2f, 0.4f), mats.pillars[def], false);

            var zone = go.AddComponent<StationZone>();
            SetRef(zone, "definition", def);
            SetRef(zone, "settings", data.game);
            SetRef(zone, "zone", box);
        }

        // ---------- Грузовик ----------

        private static TruckController BuildTruck(DataSet data, Mats mats)
        {
            var root = new GameObject("Truck");
            root.transform.position = new Vector3(0, 1.5f, -40f);
            root.AddComponent<Rigidbody>();
            var controller = root.AddComponent<TruckController>();
            var grid = root.AddComponent<BodyGrid>();

            var t = root.transform;
            // Рама, кабина, стекло
            Prim(PrimitiveType.Cube, "Chassis", t, new Vector3(0, 0.55f, 0), new Vector3(2.2f, 0.3f, 6.2f), mats.body, true);
            Prim(PrimitiveType.Cube, "Cab", t, new Vector3(0, 1.45f, 2.1f), new Vector3(2.2f, 1.5f, 1.6f), mats.cab, true);
            Prim(PrimitiveType.Cube, "Windshield", t, new Vector3(0, 1.75f, 2.91f), new Vector3(1.9f, 0.6f, 0.05f), mats.glass, false);

            // Борта кузова (только визуал; сверху открыто — виден вид в кузов)
            Prim(PrimitiveType.Cube, "WallLeft", t, new Vector3(-1.08f, 1.4f, -0.9f), new Vector3(0.06f, 1.4f, 4.2f), mats.wall, false);
            Prim(PrimitiveType.Cube, "WallRight", t, new Vector3(1.08f, 1.4f, -0.9f), new Vector3(0.06f, 1.4f, 4.2f), mats.wall, false);
            Prim(PrimitiveType.Cube, "WallBack", t, new Vector3(0, 1.4f, -3.03f), new Vector3(2.2f, 1.4f, 0.06f), mats.wall, false);

            // Начало координат сетки: центр пола кузова
            var origin = new GameObject("GridOrigin").transform;
            origin.SetParent(t, false);
            origin.localPosition = new Vector3(0, 0.7f, -0.9f);
            SetRef(grid, "settings", data.game);
            SetRef(grid, "gridOrigin", origin);

            // Колёса: FL, FR, RL, RR
            var wheelPos = new[]
            {
                new Vector3(-1.1f, 0.1f, 2.0f), new Vector3(1.1f, 0.1f, 2.0f),
                new Vector3(-1.1f, 0.1f, -2.0f), new Vector3(1.1f, 0.1f, -2.0f)
            };
            var names = new[] { "FL", "FR", "RL", "RR" };
            var colliders = new List<WheelCollider>();
            var visuals = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                var wcGo = new GameObject("WheelCollider_" + names[i]);
                wcGo.transform.SetParent(t, false);
                wcGo.transform.localPosition = wheelPos[i];
                var wc = wcGo.AddComponent<WheelCollider>();
                wc.radius = 0.45f;
                wc.mass = 20f;
                colliders.Add(wc);

                var pivot = new GameObject("WheelVisual_" + names[i]).transform;
                pivot.SetParent(t, false);
                pivot.localPosition = wheelPos[i];
                var mesh = Prim(PrimitiveType.Cylinder, "Mesh", pivot, Vector3.zero, new Vector3(0.9f, 0.14f, 0.9f), mats.wheel, false);
                mesh.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                visuals.Add(pivot);
            }

            SetRef(controller, "settings", data.truck);
            SetRefs(controller, "wheels", colliders);
            SetRefs(controller, "wheelVisuals", visuals);
            return controller;
        }

        // ---------- Камеры ----------

        private static CinemachineCamera BuildCameras(TruckController truck, out GameObject buildCamObject)
        {
            // Основная камера с Brain
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            cam.farClipPlane = 1200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = truck.transform.position + new Vector3(0, 4.5f, -10f);

            // Камера следования
            var followGo = new GameObject("FollowCamera");
            followGo.transform.position = camGo.transform.position;
            var follow = followGo.AddComponent<CinemachineCamera>();
            follow.Follow = truck.transform;
            follow.LookAt = truck.transform;
            follow.Lens.FieldOfView = 55f;
            var body = followGo.AddComponent<CinemachineFollow>();
            body.FollowOffset = new Vector3(0, 4.5f, -10f);
            followGo.AddComponent<CinemachineRotationComposer>();

            // Камера в кузов: ребёнок грузовика, смотрит строго вниз, перёд грузовика — вправо на экране
            buildCamObject = new GameObject("BuildCamera");
            buildCamObject.transform.SetParent(truck.transform, false);
            buildCamObject.transform.localPosition = new Vector3(0, 5.2f, -0.9f);
            buildCamObject.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);
            var buildCam = buildCamObject.AddComponent<CinemachineCamera>();
            buildCam.Lens.FieldOfView = 60f;
            buildCamObject.SetActive(false);
            return follow;
        }

        // ---------- Менеджеры ----------

        private static GameObject BuildManagers(DataSet data, TruckController truck, Light sun, GameObject buildCam, CinemachineCamera follow)
        {
            var go = new GameObject("Managers");
            go.AddComponent<GameInput>();

            var res = go.AddComponent<ResourceManager>();
            SetRefs(res, "definitions", data.resources);

            var warnings = go.AddComponent<WarningCenter>();
            SetRef(warnings, "settings", data.game);

            go.AddComponent<ModuleSimulator>();

            var build = go.AddComponent<BuildModeController>();
            SetRef(build, "settings", data.game);
            SetRef(build, "truck", truck);
            SetRefs(build, "availableModules", data.modules);

            var switcher = go.AddComponent<CameraModeSwitcher>();
            SetRef(switcher, "build", build);
            SetRef(switcher, "buildCamera", buildCam);

            var save = go.AddComponent<SaveSystem>();
            SetRef(save, "truck", truck);
            SetRefs(save, "catalog", data.modules);
            return go;
        }

        // ---------- UI ----------

        private static void BuildUi(TruckController truck, GameObject managers)
        {
            var uiGo = new GameObject("UI");
            var hud = uiGo.AddComponent<HudController>();
            var panel = uiGo.AddComponent<BuildPanelUI>();
            var build = managers.GetComponent<BuildModeController>();
            SetRef(hud, "truck", truck);
            SetRef(hud, "build", build);
            SetRef(hud, "buildPanel", panel);
            SetRef(panel, "build", build);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        // ================= Помощники =================

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefs<T>(Object target, string field, IList<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}");
                return;
            }
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

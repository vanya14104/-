using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static TruckCamper.EditorTools.BuilderUtil;

namespace TruckCamper.EditorTools
{
    /// <summary>Набор ассетов-данных, создаваемых билдером: ресурсы, предметы, чертежи, станции, настройки.</summary>
    public class GameData
    {
        public List<ResourceDefinition> resources = new List<ResourceDefinition>();
        public Dictionary<string, ItemDefinition> items = new Dictionary<string, ItemDefinition>();
        public List<BlueprintDefinition> blueprints = new List<BlueprintDefinition>();
        public Dictionary<string, StationDefinition> stations = new Dictionary<string, StationDefinition>();
        public GameSettings game;
        public TruckSettings truck;
        public JunkTable junk;
        public GameCatalog catalog;
        public ItemDefinition Item(string id) => items[id];
    }

    public static class GameDataBuilder
    {
        public const string DataDir = "Assets/Data";
        public const string ResourcesDir = "Assets/Data/Resources";
        public const string ItemsDir = "Assets/Data/Items";
        public const string BlueprintsDir = "Assets/Data/Blueprints";
        public const string StationsDir = "Assets/Data/Stations";
        public const string SettingsDir = "Assets/Data/Settings";

        // Цвета материалов
        private static readonly Color Wood = new Color(0.78f, 0.58f, 0.34f);
        private static readonly Color Plywood = new Color(0.88f, 0.74f, 0.5f);
        private static readonly Color Steel = new Color(0.62f, 0.65f, 0.7f);
        private static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);
        private static readonly Color Red = new Color(0.75f, 0.2f, 0.15f);

        public static void EnsureFolders()
        {
            foreach (var path in new[] { "Assets/Scenes", DataDir, ResourcesDir, ItemsDir, BlueprintsDir, StationsDir, SettingsDir,
                                         MaterialsDir, PaletteDir, "Assets/Generated" })
            {
                if (AssetDatabase.IsValidFolder(path)) continue;
                int slash = path.LastIndexOf('/');
                AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
            }
        }

        public static GameData Create()
        {
            var d = new GameData();
            CreateResources(d);
            CreateItems(d);
            CreateBlueprints(d);
            CreateStations(d);
            CreateSettings(d);
            return d;
        }

        // ---------- Ресурсы ----------

        private static void CreateResources(GameData d)
        {
            ResourceDefinition Res(string file, ResourceType type, string name, string unit, float max, float start, Color color, int decimals, bool bar = true) =>
                LoadOrCreate<ResourceDefinition>($"{ResourcesDir}/{file}.asset", r =>
                {
                    r.type = type; r.displayName = name; r.unit = unit; r.baseMax = max; r.startValue = start;
                    r.color = color; r.decimals = decimals; r.showBar = bar;
                });

            d.resources.Add(Res("Fuel", ResourceType.Fuel, "Топливо", "л", 60f, 40f, new Color(1f, 0.65f, 0.1f), 1));
            // Базовый максимум заряда — стартёрная батарея грузовика (фары и свет в кузове)
            d.resources.Add(Res("Charge", ResourceType.Charge, "Заряд", "кВт·ч", 1f, 1f, new Color(1f, 0.92f, 0.2f), 2));
            d.resources.Add(Res("CleanWater", ResourceType.CleanWater, "Чистая вода", "л", 0f, 0f, new Color(0.3f, 0.7f, 1f), 1));
            d.resources.Add(Res("DirtyWater", ResourceType.DirtyWater, "Грязная вода", "л", 0f, 0f, new Color(0.6f, 0.42f, 0.25f), 1));
            d.resources.Add(Res("Money", ResourceType.Materials, "Деньги", "", 999999f, 400f, new Color(0.6f, 0.9f, 0.5f), 0, false));
        }

        // ---------- Предметы ----------

        private static void CreateItems(GameData d)
        {
            void Item(string id, string name, ItemShape shape, Vector3 size, Color color, float mass, float price, float scrap,
                bool alongZ = false, System.Action<ItemDefinition> extra = null)
            {
                d.items[id] = LoadOrCreate<ItemDefinition>($"{ItemsDir}/{id}.asset", i =>
                {
                    i.displayName = name; i.shape = shape; i.size = size; i.color = color; i.mass = mass;
                    i.shopPrice = price; i.scrapValue = scrap; i.cylinderAlongZ = alongZ;
                    extra?.Invoke(i);
                });
            }

            Item("Brus", "Брус", ItemShape.Box, new Vector3(0.08f, 0.08f, 0.8f), Wood, 1.5f, 10, 0);
            Item("Plywood", "Фанера", ItemShape.Box, new Vector3(0.9f, 0.04f, 0.6f), Plywood, 2.5f, 15, 0);
            Item("Screws", "Шурупы", ItemShape.Box, new Vector3(0.14f, 0.08f, 0.1f), new Color(0.7f, 0.7f, 0.75f), 0.3f, 8, 0, false,
                i => { i.stackable = true; i.maxStack = 40; });
            Item("Pipe", "Труба", ItemShape.Cylinder, new Vector3(0.05f, 0.05f, 0.5f), Steel, 1f, 12, 4, true);
            Item("Hose", "Шланг", ItemShape.Cylinder, new Vector3(0.05f, 0.05f, 0.6f), Dark, 0.6f, 14, 2, true);
            Item("Wire", "Провод", ItemShape.Cylinder, new Vector3(0.14f, 0.07f, 0.14f), Red, 0.4f, 10, 3);
            Item("Mattress", "Матрас", ItemShape.Box, new Vector3(1.0f, 0.18f, 0.7f), new Color(0.85f, 0.88f, 0.96f), 4f, 60, 0);
            Item("Sink", "Раковина", ItemShape.Box, new Vector3(0.45f, 0.18f, 0.4f), new Color(0.85f, 0.88f, 0.92f), 3f, 45, 6);
            Item("WaterTank", "Бак воды", ItemShape.Cylinder, new Vector3(0.5f, 0.5f, 0.9f), new Color(0.25f, 0.55f, 0.95f), 6f, 120, 25, true);
            Item("DrainTank", "Бак слива", ItemShape.Cylinder, new Vector3(0.5f, 0.5f, 0.9f), new Color(0.55f, 0.4f, 0.25f), 6f, 90, 20, true);
            Item("Battery", "Аккумулятор", ItemShape.Box, new Vector3(0.3f, 0.22f, 0.2f), new Color(0.9f, 0.8f, 0.15f), 7f, 150, 30, false,
                i => { i.hasAccent = true; i.accentSize = new Vector3(0.22f, 0.04f, 0.06f); i.accentPosition = new Vector3(0, 0.13f, 0); i.accentColor = Dark; });
            Item("SolarPanel", "Солнечная панель", ItemShape.Box, new Vector3(0.9f, 0.05f, 0.65f), new Color(0.1f, 0.18f, 0.45f), 5f, 220, 50);
            Item("Stove", "Плитка", ItemShape.Box, new Vector3(0.5f, 0.12f, 0.4f), new Color(0.82f, 0.82f, 0.85f), 4f, 110, 20, false,
                i => { i.hasAccent = true; i.accentSize = new Vector3(0.3f, 0.02f, 0.15f); i.accentPosition = new Vector3(0, 0.07f, 0); i.accentColor = Dark; });
            Item("Lamp", "Лампа", ItemShape.Sphere, new Vector3(0.2f, 0.2f, 0.2f), new Color(1f, 0.95f, 0.7f), 0.5f, 25, 0);
            Item("ScrapMetal", "Металлолом", ItemShape.Box, new Vector3(0.25f, 0.08f, 0.18f), new Color(0.45f, 0.4f, 0.38f), 2f, 0, 8);

            Item("Screwdriver", "Шуруповёрт", ItemShape.Cylinder, new Vector3(0.05f, 0.05f, 0.26f), new Color(0.95f, 0.5f, 0.1f), 0.6f, 90, 0, true,
                i => { i.tool = ToolType.Screwdriver; i.hasAccent = true; i.accentSize = new Vector3(0.02f, 0.02f, 0.1f); i.accentPosition = new Vector3(0, 0, 0.17f); i.accentColor = Steel; });
            Item("Wrench", "Гаечный ключ", ItemShape.Box, new Vector3(0.04f, 0.015f, 0.3f), Steel, 0.7f, 40, 0, false,
                i => { i.tool = ToolType.Wrench; i.hasAccent = true; i.accentSize = new Vector3(0.09f, 0.015f, 0.06f); i.accentPosition = new Vector3(0, 0, 0.17f); i.accentColor = Steel; });
            Item("Hammer", "Молоток", ItemShape.Box, new Vector3(0.035f, 0.035f, 0.3f), Wood, 1f, 30, 0, false,
                i => { i.tool = ToolType.Hammer; i.hasAccent = true; i.accentSize = new Vector3(0.1f, 0.05f, 0.05f); i.accentPosition = new Vector3(0, 0, 0.15f); i.accentColor = Dark; });
        }

        // ---------- Чертежи ----------

        private static StageRequirement R(ItemDefinition item, int count) => new StageRequirement { item = item, count = count };

        private static StagePiece P(ItemShape shape, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default, bool emissive = false) =>
            new StagePiece { shape = shape, position = pos, scale = scale, color = color, euler = euler, emissive = emissive };

        private static BlueprintStage S(string name, ToolType tool, float seconds, StageRequirement[] reqs, params StagePiece[] pieces) =>
            new BlueprintStage { name = name, tool = tool, workSeconds = seconds, requirements = reqs, pieces = pieces };

        private static void CreateBlueprints(GameData d)
        {
            var box = ItemShape.Box;
            var cyl = ItemShape.Cylinder;
            var sph = ItemShape.Sphere;
            var i = d.items;
            var none = ToolType.None;
            var screw = ToolType.Screwdriver;
            var wrench = ToolType.Wrench;

            BlueprintDefinition Bp(string id, string name, string desc, Vector2Int size, PlacementSurface surface, float height,
                BlueprintStage[] stages, System.Action<BlueprintDefinition> extra = null)
            {
                var bp = LoadOrCreate<BlueprintDefinition>($"{BlueprintsDir}/{id}.asset", b =>
                {
                    b.displayName = name; b.description = desc; b.size = size; b.surface = surface; b.colliderHeight = height;
                    b.stages = stages;
                    extra?.Invoke(b);
                });
                return bp;
            }

            // Баки: сначала они нужны раковине
            var tankPipe = P(cyl, new Vector3(0.45f, 0.8f, 0f), new Vector3(0.05f, 0.18f, 0.05f), Steel);
            var tankPipe2 = P(cyl, new Vector3(0.45f, 0.88f, 0.08f), new Vector3(0.05f, 0.3f, 0.05f), Steel, new Vector3(90, 0, 0));

            var water = Bp("WaterTankBp", "Бак чистой воды", "Хранит чистую воду для раковины. +50 л к максимуму.",
                new Vector2Int(1, 2), PlacementSurface.Floor, 0.8f, new[]
                {
                    S("Установка бака", none, 0, new[] { R(i["WaterTank"], 1) },
                        P(cyl, new Vector3(0, 0.36f, 0), new Vector3(0.62f, 1.3f, 0.62f), new Color(0.25f, 0.55f, 0.95f), new Vector3(0, 0, 90))),
                    S("Подключение", wrench, 2.5f, new[] { R(i["Pipe"], 1) }, tankPipe, tankPipe2)
                }, b => b.capacityBonus = new[] { new ResourceAmount(ResourceType.CleanWater, 50f) });

            var drain = Bp("DrainTankBp", "Бак слива", "Принимает грязную воду из раковины. +40 л к максимуму.",
                new Vector2Int(1, 2), PlacementSurface.Floor, 0.8f, new[]
                {
                    S("Установка бака", none, 0, new[] { R(i["DrainTank"], 1) },
                        P(cyl, new Vector3(0, 0.36f, 0), new Vector3(0.62f, 1.3f, 0.62f), new Color(0.55f, 0.4f, 0.25f), new Vector3(0, 0, 90))),
                    S("Подключение", wrench, 2.5f, new[] { R(i["Pipe"], 1) }, tankPipe, tankPipe2)
                }, b => b.capacityBonus = new[] { new ResourceAmount(ResourceType.DirtyWater, 40f) });

            var sink = Bp("SinkBp", "Раковина", "Тратит чистую воду, добавляет грязную. Работает, только если подключена к бакам воды и слива.",
                new Vector2Int(1, 1), PlacementSurface.Floor, 0.8f, new[]
                {
                    S("Тумба", screw, 2.5f, new[] { R(i["Plywood"], 2) },
                        P(box, new Vector3(0, 0.25f, 0), new Vector3(0.62f, 0.5f, 0.6f), Plywood),
                        P(box, new Vector3(0, 0.52f, 0), new Vector3(0.66f, 0.04f, 0.64f), Wood)),
                    S("Чаша", none, 0, new[] { R(i["Sink"], 1) },
                        P(cyl, new Vector3(0, 0.545f, 0), new Vector3(0.4f, 0.03f, 0.4f), new Color(0.8f, 0.85f, 0.92f)),
                        P(cyl, new Vector3(0, 0.62f, -0.2f), new Vector3(0.04f, 0.14f, 0.04f), Steel)),
                    S("Подключение", wrench, 3f, new[] { R(i["Pipe"], 1), R(i["Hose"], 1) },
                        P(cyl, new Vector3(0, 0.3f, -0.34f), new Vector3(0.05f, 0.6f, 0.05f), Steel),
                        P(box, new Vector3(0.15f, 0.12f, -0.36f), new Vector3(0.04f, 0.04f, 0.25f), Dark))
                }, b =>
                {
                    b.consumption = new[] { new ResourceAmount(ResourceType.CleanWater, 0.15f) };
                    b.production = new[] { new ResourceAmount(ResourceType.DirtyWater, 0.15f) };
                    b.toggleable = true;
                    b.requires = new[] { water, drain };
                });

            var battery = Bp("BatteryBp", "Аккумулятор", "Хранит заряд. +5 кВт·ч к максимуму.",
                new Vector2Int(1, 1), PlacementSurface.Floor, 0.6f, new[]
                {
                    S("Установка", none, 0, new[] { R(i["Battery"], 1) },
                        P(box, new Vector3(0, 0.18f, 0), new Vector3(0.5f, 0.36f, 0.34f), new Color(0.9f, 0.8f, 0.15f)),
                        P(cyl, new Vector3(0.12f, 0.39f, 0), new Vector3(0.06f, 0.05f, 0.06f), Dark),
                        P(cyl, new Vector3(-0.12f, 0.39f, 0), new Vector3(0.06f, 0.05f, 0.06f), Dark)),
                    S("Клеммы", screw, 2f, new[] { R(i["Wire"], 2) },
                        P(box, new Vector3(0.12f, 0.46f, 0.1f), new Vector3(0.03f, 0.03f, 0.25f), Red),
                        P(box, new Vector3(-0.12f, 0.46f, 0.1f), new Vector3(0.03f, 0.03f, 0.25f), Dark))
                }, b => b.capacityBonus = new[] { new ResourceAmount(ResourceType.Charge, 5f) });

            var wiring = Bp("WiringBp", "Проводка", "Щиток и кабели. Без проводки электромодули не работают.",
                new Vector2Int(1, 1), PlacementSurface.Floor, 1.2f, new[]
                {
                    S("Щиток", screw, 2f, new[] { R(i["Plywood"], 1), R(i["Screws"], 4) },
                        P(box, new Vector3(0, 0.3f, -0.3f), new Vector3(0.06f, 0.6f, 0.06f), Wood),
                        P(box, new Vector3(0, 0.85f, -0.3f), new Vector3(0.45f, 0.55f, 0.12f), Steel)),
                    S("Кабели", screw, 3f, new[] { R(i["Wire"], 4) },
                        P(box, new Vector3(0, 0.03f, 0f), new Vector3(0.04f, 0.03f, 0.6f), Red),
                        P(box, new Vector3(0.15f, 0.03f, 0f), new Vector3(0.04f, 0.03f, 0.6f), Dark))
                });

            var solar = Bp("SolarBp", "Солнечная панель", "Даёт заряд днём. Ставится на крышу (лестница сзади). Нужны аккумулятор и проводка.",
                new Vector2Int(2, 1), PlacementSurface.Roof, 0.4f, new[]
                {
                    S("Рама", screw, 2.5f, new[] { R(i["Brus"], 2) },
                        P(box, new Vector3(0.28f, 0.07f, 0), new Vector3(0.06f, 0.06f, 1.3f), Steel),
                        P(box, new Vector3(-0.28f, 0.07f, 0), new Vector3(0.06f, 0.06f, 1.3f), Steel)),
                    S("Панель", none, 0, new[] { R(i["SolarPanel"], 1) },
                        P(box, new Vector3(0, 0.12f, 0), new Vector3(0.66f, 0.04f, 1.3f), new Color(0.1f, 0.18f, 0.45f))),
                    S("Подключение", screw, 2f, new[] { R(i["Wire"], 2) },
                        P(box, new Vector3(0.3f, 0.06f, 0.65f), new Vector3(0.04f, 0.04f, 0.3f), Dark))
                }, b =>
                {
                    b.production = new[] { new ResourceAmount(ResourceType.Charge, 0.02f) };
                    b.productionScalesWithSunlight = true;
                    b.requires = new[] { battery, wiring };
                });

            var stove = Bp("StoveBp", "Плитка", "Электроплитка: тратит заряд. Включается на E. Нужна проводка.",
                new Vector2Int(1, 1), PlacementSurface.Floor, 0.5f, new[]
                {
                    S("Установка", none, 0, new[] { R(i["Stove"], 1) },
                        P(box, new Vector3(0, 0.15f, 0), new Vector3(0.6f, 0.3f, 0.55f), new Color(0.82f, 0.82f, 0.85f)),
                        P(cyl, new Vector3(-0.14f, 0.31f, 0.12f), new Vector3(0.2f, 0.015f, 0.2f), Dark),
                        P(cyl, new Vector3(0.14f, 0.31f, -0.12f), new Vector3(0.2f, 0.015f, 0.2f), Dark)),
                    S("Подключение", screw, 2f, new[] { R(i["Wire"], 1) },
                        P(box, new Vector3(0, 0.03f, -0.4f), new Vector3(0.04f, 0.03f, 0.2f), Red))
                }, b =>
                {
                    b.consumption = new[] { new ResourceAmount(ResourceType.Charge, 0.01f) };
                    b.toggleable = true;
                    b.requires = new[] { wiring };
                });

            var lamp = Bp("LampBp", "Светильник", "Торшер. Тратит немного заряда, светит в кузове. Нужна проводка.",
                new Vector2Int(1, 1), PlacementSurface.Floor, 1.7f, new[]
                {
                    S("Стойка и лампа", screw, 2f, new[] { R(i["Brus"], 1), R(i["Lamp"], 1) },
                        P(cyl, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.06f, 0.3f), Dark),
                        P(cyl, new Vector3(0, 0.8f, 0), new Vector3(0.05f, 1.6f, 0.05f), Steel),
                        P(sph, new Vector3(0, 1.65f, 0), new Vector3(0.28f, 0.28f, 0.28f), new Color(1f, 0.95f, 0.7f), default, true)),
                    S("Подключение", screw, 2f, new[] { R(i["Wire"], 1) },
                        P(box, new Vector3(0.1f, 0.02f, 0.2f), new Vector3(0.03f, 0.02f, 0.4f), Dark))
                }, b =>
                {
                    b.consumption = new[] { new ResourceAmount(ResourceType.Charge, 0.003f) };
                    b.toggleable = true;
                    b.emitsLight = true;
                    b.startsEnabled = true;
                    b.requires = new[] { wiring };
                });

            var bed = Bp("BedBp", "Кровать", "Каркас из брусьев, фанерный настил и матрас.",
                new Vector2Int(2, 3), PlacementSurface.Floor, 0.7f, new[]
                {
                    S("Каркас", screw, 3f, new[] { R(i["Brus"], 4) },
                        P(box, new Vector3(0, 0.18f, 0.65f), new Vector3(2.0f, 0.07f, 0.07f), Wood),
                        P(box, new Vector3(0, 0.18f, -0.65f), new Vector3(2.0f, 0.07f, 0.07f), Wood),
                        P(box, new Vector3(1.0f, 0.18f, 0), new Vector3(0.07f, 0.07f, 1.2f), Wood),
                        P(box, new Vector3(-1.0f, 0.18f, 0), new Vector3(0.07f, 0.07f, 1.2f), Wood)),
                    S("Настил", screw, 3f, new[] { R(i["Plywood"], 2), R(i["Screws"], 8) },
                        P(box, new Vector3(0.52f, 0.235f, 0), new Vector3(1.01f, 0.03f, 1.28f), Plywood),
                        P(box, new Vector3(-0.52f, 0.235f, 0), new Vector3(1.01f, 0.03f, 1.28f), Plywood)),
                    S("Матрас", none, 0, new[] { R(i["Mattress"], 1) },
                        P(box, new Vector3(0, 0.34f, 0), new Vector3(1.96f, 0.17f, 1.26f), new Color(0.85f, 0.88f, 0.96f)),
                        P(box, new Vector3(-0.65f, 0.46f, 0), new Vector3(0.55f, 0.1f, 0.8f), Color.white))
                });

            var wardrobe = Bp("WardrobeBp", "Шкаф", "Шкаф для вещей (пока просто уют).",
                new Vector2Int(1, 2), PlacementSurface.Floor, 1.9f, new[]
                {
                    S("Каркас", screw, 3f, new[] { R(i["Brus"], 4) },
                        P(box, new Vector3(0.67f, 0.9f, 0.31f), new Vector3(0.06f, 1.8f, 0.06f), Wood),
                        P(box, new Vector3(-0.67f, 0.9f, 0.31f), new Vector3(0.06f, 1.8f, 0.06f), Wood),
                        P(box, new Vector3(0.67f, 0.9f, -0.31f), new Vector3(0.06f, 1.8f, 0.06f), Wood),
                        P(box, new Vector3(-0.67f, 0.9f, -0.31f), new Vector3(0.06f, 1.8f, 0.06f), Wood)),
                    S("Стенки", screw, 3f, new[] { R(i["Plywood"], 3), R(i["Screws"], 8) },
                        P(box, new Vector3(0, 0.9f, -0.33f), new Vector3(1.4f, 1.8f, 0.03f), Plywood),
                        P(box, new Vector3(0.69f, 0.9f, 0), new Vector3(0.03f, 1.8f, 0.66f), Plywood),
                        P(box, new Vector3(-0.69f, 0.9f, 0), new Vector3(0.03f, 1.8f, 0.66f), Plywood),
                        P(box, new Vector3(0, 1.8f, 0), new Vector3(1.4f, 0.03f, 0.7f), Wood))
                });

            var table = Bp("TableBp", "Стол", "Стол на четырёх ножках.",
                new Vector2Int(2, 1), PlacementSurface.Floor, 0.8f, new[]
                {
                    S("Ножки", screw, 3f, new[] { R(i["Brus"], 4) },
                        P(box, new Vector3(0.3f, 0.35f, 0.65f), new Vector3(0.06f, 0.7f, 0.06f), Wood),
                        P(box, new Vector3(-0.3f, 0.35f, 0.65f), new Vector3(0.06f, 0.7f, 0.06f), Wood),
                        P(box, new Vector3(0.3f, 0.35f, -0.65f), new Vector3(0.06f, 0.7f, 0.06f), Wood),
                        P(box, new Vector3(-0.3f, 0.35f, -0.65f), new Vector3(0.06f, 0.7f, 0.06f), Wood)),
                    S("Столешница", screw, 2f, new[] { R(i["Plywood"], 1), R(i["Screws"], 4) },
                        P(box, new Vector3(0, 0.72f, 0), new Vector3(0.7f, 0.04f, 1.4f), Plywood))
                });

            d.blueprints.AddRange(new[] { bed, sink, water, drain, battery, wiring, solar, stove, lamp, wardrobe, table });
        }

        // ---------- Станции ----------

        private static void CreateStations(GameData d)
        {
            void St(string id, string name, string connector, StationKind kind, ResourceType res, Color color, float rate, float price)
            {
                d.stations[id] = LoadOrCreate<StationDefinition>($"{StationsDir}/{id}.asset", s =>
                {
                    s.displayName = name; s.connectorName = connector; s.kind = kind; s.resource = res;
                    s.color = color; s.hoseColor = new Color(0.08f, 0.08f, 0.1f); s.ratePerSecond = rate; s.pricePerUnit = price;
                });
            }
            St("FuelStation", "Заправка", "пистолет", StationKind.Refill, ResourceType.Fuel, new Color(1f, 0.6f, 0.1f), 6f, 2f);
            St("ChargeStation", "Зарядка", "шнур", StationKind.Refill, ResourceType.Charge, new Color(1f, 0.95f, 0.2f), 0.5f, 12f);
            St("WaterPump", "Колонка", "шланг", StationKind.Refill, ResourceType.CleanWater, new Color(0.3f, 0.7f, 1f), 8f, 0.5f);
            St("DrainSpot", "Слив", "шланг", StationKind.Drain, ResourceType.DirtyWater, new Color(0.7f, 0.4f, 0.8f), 10f, 0f);
        }

        // ---------- Настройки ----------

        private static void CreateSettings(GameData d)
        {
            d.game = LoadOrCreate<GameSettings>($"{SettingsDir}/GameSettings.asset", null);
            d.truck = LoadOrCreate<TruckSettings>($"{SettingsDir}/TruckSettings.asset", null);

            d.junk = LoadOrCreate<JunkTable>($"{SettingsDir}/JunkTable.asset", j =>
            {
                JunkEntry E(string id, float w, int min = 1, int max = 1) => new JunkEntry { item = d.items[id], weight = w, minCount = min, maxCount = max };
                j.entries = new[]
                {
                    E("ScrapMetal", 6f), E("Brus", 3f), E("Plywood", 3f), E("Screws", 2f, 6, 18), E("Pipe", 2f), E("Hose", 1.5f),
                    E("Wire", 2f), E("Lamp", 0.5f), E("Sink", 0.4f), E("Mattress", 0.4f), E("Battery", 0.3f), E("Stove", 0.2f),
                    E("WaterTank", 0.2f), E("DrainTank", 0.2f), E("SolarPanel", 0.1f),
                    E("Wrench", 0.3f), E("Hammer", 0.3f), E("Screwdriver", 0.15f)
                };
            });

            d.catalog = LoadOrCreate<GameCatalog>($"{SettingsDir}/GameCatalog.asset", null);
            d.catalog.items = new List<ItemDefinition>(d.items.Values).ToArray();
            d.catalog.blueprints = d.blueprints.ToArray();
            EditorUtility.SetDirty(d.catalog);
        }

        /// <summary>Материалы-шаблоны и физические материалы, ссылки на них в GameSettings.</summary>
        public static void CreateSharedMaterials(GameData d)
        {
            var lit = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Lit.mat");
            if (lit == null)
            {
                lit = new Material(LitShader());
                lit.SetFloat("_Smoothness", 0.15f);
                lit.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(lit, $"{MaterialsDir}/Lit.mat");
            }

            var holo = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Hologram.mat");
            if (holo == null)
            {
                holo = new Material(LitShader());
                var c = new Color(0.2f, 1f, 0.3f, 0.4f);
                holo.SetColor("_BaseColor", c);
                holo.SetColor("_Color", c);
                holo.SetFloat("_Surface", 1f);
                holo.SetFloat("_Blend", 0f);
                holo.SetFloat("_SrcBlend", 5f);
                holo.SetFloat("_DstBlend", 10f);
                holo.SetFloat("_ZWrite", 0f);
                holo.SetOverrideTag("RenderType", "Transparent");
                holo.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                holo.renderQueue = 3000;
                holo.SetShaderPassEnabled("ShadowCaster", false);
                AssetDatabase.CreateAsset(holo, $"{MaterialsDir}/Hologram.mat");
            }

            string pmPath = $"{SettingsDir}/ItemPhysics.asset";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
            if (pm == null)
            {
                pm = new PhysicsMaterial("ItemPhysics") { dynamicFriction = 0.3f, staticFriction = 0.35f, bounciness = 0.05f };
                AssetDatabase.CreateAsset(pm, pmPath);
            }

            d.game.litMaterial = lit;
            d.game.holoMaterial = holo;
            d.game.itemPhysics = pm;
            EditorUtility.SetDirty(d.game);
        }
    }
}

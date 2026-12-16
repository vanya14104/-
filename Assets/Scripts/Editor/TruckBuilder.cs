using UnityEditor;
using UnityEngine;
using static TruckCamper.EditorTools.BuilderUtil;

namespace TruckCamper.EditorTools
{
    /// <summary>Ссылки на части собранного грузовика (нужны сборщику игрока и сохранению).</summary>
    public class TruckRefs
    {
        public GameObject root;
        public TruckController truck;
        public TruckCabin cabin;
        public TruckElectrics electrics;
    }

    /// <summary>Собирает грузовик из примитивов: кабина, закрытый кузов, двери, ступенька, лестница, разъёмы, приборы.</summary>
    public static class TruckBuilder
    {
        private static readonly Color Body = new Color(0.9f, 0.9f, 0.88f);
        private static readonly Color Accent = new Color(0.18f, 0.36f, 0.62f);
        private static readonly Color Dark = new Color(0.1f, 0.1f, 0.12f);
        private static readonly Color Interior = new Color(0.72f, 0.66f, 0.58f);
        private static readonly Color Floor = new Color(0.55f, 0.43f, 0.3f);
        private static readonly Color Chrome = new Color(0.7f, 0.72f, 0.76f);

        private static Material glass;

        private static Material Glass()
        {
            if (glass != null) return glass;
            string path = $"{MaterialsDir}/Glass.mat";
            glass = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glass != null) return glass;
            glass = new Material(LitShader());
            var c = new Color(0.55f, 0.75f, 0.85f, 0.25f);
            glass.SetColor("_BaseColor", c);
            glass.SetColor("_Color", c);
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_Blend", 0f);
            glass.SetFloat("_SrcBlend", 5f);
            glass.SetFloat("_DstBlend", 10f);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_Smoothness", 0.9f);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = 3000;
            AssetDatabase.CreateAsset(glass, path);
            return glass;
        }

        private static GameObject GlassPane(string name, Transform parent, Vector3 pos, Vector3 scale)
        {
            var g = Box(name, parent, pos, scale, Color.white, false);
            g.GetComponent<Renderer>().sharedMaterial = Glass();
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static TruckRefs Build(GameData d, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject("Truck");
            root.transform.SetPositionAndRotation(position, rotation);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = d.truck.mass;
            var t = root.transform;

            BuildChassis(t);
            BuildCargo(t);
            BuildCab(t);
            var wheels = BuildWheels(t);
            BuildRearDoors(t);
            BuildStepAndLadder(t);
            BuildPorts(t);
            BuildLights(t, out var headlights, out var lenses, out var interiorLight);
            BuildGrids(t);

            var truck = root.AddComponent<TruckController>();
            SetRef(truck, "settings", d.truck);
            SetRefs(truck, "wheels", wheels.colliders);
            SetRefs(truck, "wheelVisuals", wheels.visuals);

            var cabin = BuildCabinParts(t, truck);

            var electrics = root.AddComponent<TruckElectrics>();
            SetRef(electrics, "settings", d.truck);
            SetRef(electrics, "cabin", cabin);
            SetRefs(electrics, "headlights", headlights);
            SetRef(electrics, "interiorLight", interiorLight);
            SetRefs(electrics, "lensRenderers", lenses);

            // Выключатель света в кузове
            var sw = Box("LightSwitch", t, new Vector3(0.99f, 1.5f, -2.6f), new Vector3(0.05f, 0.14f, 0.1f), Color.white, true);
            var swc = sw.AddComponent<LightSwitch>();
            SetRef(swc, "electrics", electrics);

            // Звук двигателя
            var engine = Empty("EngineSound", t, new Vector3(0f, 0.8f, 3f));
            var src = engine.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            var ea = engine.gameObject.AddComponent<EngineAudio>();
            SetRef(ea, "truck", truck);

            return new TruckRefs { root = root, truck = truck, cabin = cabin, electrics = electrics };
        }

        // ---------- Шасси ----------

        private static void BuildChassis(Transform t)
        {
            Box("Chassis", t, new Vector3(0f, 0.25f, 0.35f), new Vector3(2.2f, 0.2f, 6.7f), Dark, true);
            // Пол кузова (видимая часть поверх шасси)
            Box("CargoFloor", t, new Vector3(0f, 0.345f, -0.8f), new Vector3(2.04f, 0.02f, 4.5f), Floor, false);
            // Бамперы
            Box("FrontBumper", t, new Vector3(0f, 0.3f, 3.72f), new Vector3(2.3f, 0.3f, 0.15f), Chrome, true);
            Box("RearBumper", t, new Vector3(0f, 0.2f, -3.08f), new Vector3(2.3f, 0.14f, 0.12f), Chrome, false);
        }

        // ---------- Кузов (закрытый фургон) ----------

        private static void BuildCargo(Transform t)
        {
            var cargo = Empty("Cargo", t, Vector3.zero);
            const float zMin = -3.05f, zMax = 1.45f;
            const float y0 = 0.35f, y1 = 2.6f;
            float midZ = (zMin + zMax) * 0.5f;

            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 1.06f;
                // Боковая стенка с окном (z от -1.5 до -0.5, y от 1.1 до 1.9)
                WallPiece(cargo, x, zMin, -1.5f, y0, y1);
                WallPiece(cargo, x, -0.5f, zMax, y0, y1);
                WallPiece(cargo, x, -1.5f, -0.5f, y0, 1.1f);
                WallPiece(cargo, x, -1.5f, -0.5f, 1.9f, y1);
                // Стекло и рама окна
                GlassPane("WindowGlass", cargo, new Vector3(x, 1.5f, -1.0f), new Vector3(0.02f, 0.8f, 1.0f));
                // Внутренняя обшивка светлее — её видит игрок
                Box("InnerLining", cargo, new Vector3(side * 1.015f, 1.475f, midZ), new Vector3(0.02f, 2.2f, 4.4f), Interior, false);
            }
            // Передняя стенка кузова (за ней кабина)
            Box("FrontWall", cargo, new Vector3(0f, 1.475f, 1.45f), new Vector3(2.2f, 2.25f, 0.08f), Body, true);
            Box("FrontLining", cargo, new Vector3(0f, 1.475f, 1.40f), new Vector3(2.0f, 2.2f, 0.02f), Interior, false);
            // Крыша
            Box("Roof", cargo, new Vector3(0f, 2.61f, midZ), new Vector3(2.28f, 0.08f, 4.7f), Body, true);
            Box("Ceiling", cargo, new Vector3(0f, 2.55f, midZ), new Vector3(2.0f, 0.02f, 4.4f), Interior, false);
            // Синяя полоса и бортик крыши
            Box("StripeL", cargo, new Vector3(-1.101f, 0.75f, midZ), new Vector3(0.01f, 0.18f, 4.5f), Accent, false);
            Box("StripeR", cargo, new Vector3(1.101f, 0.75f, midZ), new Vector3(0.01f, 0.18f, 4.5f), Accent, false);
            Box("RoofRimL", cargo, new Vector3(-1.1f, 2.68f, midZ), new Vector3(0.05f, 0.06f, 4.7f), Accent, false);
            Box("RoofRimR", cargo, new Vector3(1.1f, 2.68f, midZ), new Vector3(0.05f, 0.06f, 4.7f), Accent, false);
            // Задние фонари
            Box("TailL", cargo, new Vector3(-0.95f, 0.65f, -3.1f), new Vector3(0.12f, 0.25f, 0.04f), new Color(0.8f, 0.1f, 0.1f), false, default, true);
            Box("TailR", cargo, new Vector3(0.95f, 0.65f, -3.1f), new Vector3(0.12f, 0.25f, 0.04f), new Color(0.8f, 0.1f, 0.1f), false, default, true);
        }

        private static void WallPiece(Transform parent, float x, float z0, float z1, float y0, float y1)
        {
            Box("Wall", parent, new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.08f, y1 - y0, z1 - z0), Body, true);
        }

        // ---------- Кабина ----------

        private static void BuildCab(Transform t)
        {
            var cab = Empty("Cab", t, Vector3.zero);
            // Капот
            Box("Hood", cab, new Vector3(0f, 0.75f, 3.31f), new Vector3(2.2f, 0.8f, 0.78f), Accent, true);
            Box("Grille", cab, new Vector3(0f, 0.65f, 3.71f), new Vector3(1.2f, 0.4f, 0.03f), Dark, false);
            // Нижняя часть бортов кабины
            foreach (float side in new[] { -1f, 1f })
            {
                Box("CabLower", cab, new Vector3(side * 1.06f, 0.8f, 2.2f), new Vector3(0.08f, 0.9f, 1.44f), Accent, true);
                // Стойки: передняя, средняя, задняя
                Box("PillarA", cab, new Vector3(side * 1.06f, 1.75f, 2.88f), new Vector3(0.08f, 1.0f, 0.08f), Body, true);
                Box("PillarB", cab, new Vector3(side * 1.06f, 1.75f, 1.52f), new Vector3(0.08f, 1.0f, 0.08f), Body, true);
                GlassPane("SideGlass", cab, new Vector3(side * 1.06f, 1.75f, 2.2f), new Vector3(0.02f, 0.95f, 1.3f));
            }
            // Задняя стенка кабины — это передняя стенка кузова. Лобовое стекло
            GlassPane("Windshield", cab, new Vector3(0f, 1.75f, 2.92f), new Vector3(2.1f, 0.95f, 0.03f));
            Box("WindshieldTop", cab, new Vector3(0f, 2.24f, 2.9f), new Vector3(2.2f, 0.05f, 0.1f), Body, false);
            Box("CabRoof", cab, new Vector3(0f, 2.3f, 2.2f), new Vector3(2.3f, 0.08f, 1.5f), Body, true);
            Box("CabLining", cab, new Vector3(0f, 2.255f, 2.2f), new Vector3(2.0f, 0.02f, 1.4f), Interior, false);
            // Фары
            // Зеркала
            foreach (float side in new[] { -1f, 1f })
            {
                Box("MirrorArm", cab, new Vector3(side * 1.25f, 1.5f, 2.75f), new Vector3(0.2f, 0.03f, 0.03f), Dark, false);
                Box("Mirror", cab, new Vector3(side * 1.36f, 1.55f, 2.75f), new Vector3(0.04f, 0.25f, 0.16f), Dark, false);
            }
            // Приборная панель
            Box("Dash", cab, new Vector3(0f, 1.1f, 2.68f), new Vector3(2.0f, 0.2f, 0.5f), Dark, false);
            // Сиденья
            Box("SeatDriver", cab, new Vector3(-0.5f, 0.72f, 2.0f), new Vector3(0.55f, 0.14f, 0.55f), new Color(0.25f, 0.25f, 0.3f), false);
            Box("SeatDriverBack", cab, new Vector3(-0.5f, 1.15f, 1.72f), new Vector3(0.55f, 0.75f, 0.1f), new Color(0.25f, 0.25f, 0.3f), false);
            Box("SeatPass", cab, new Vector3(0.5f, 0.72f, 2.0f), new Vector3(0.55f, 0.14f, 0.55f), new Color(0.25f, 0.25f, 0.3f), false);
            Box("SeatPassBack", cab, new Vector3(0.5f, 1.15f, 1.72f), new Vector3(0.55f, 0.75f, 0.1f), new Color(0.25f, 0.25f, 0.3f), false);
            // Пол кабины
            Box("CabFloor", cab, new Vector3(0f, 0.36f, 2.2f), new Vector3(2.0f, 0.02f, 1.4f), new Color(0.2f, 0.2f, 0.22f), false);
        }

        private static TruckCabin BuildCabinParts(Transform t, TruckController truck)
        {
            var cabinGo = Empty("CabinParts", t, Vector3.zero);
            var cabin = cabinGo.gameObject.AddComponent<TruckCabin>();

            // Точка глаз водителя (камера сидит ровно здесь)
            var seat = Empty("DriverEye", cabinGo, new Vector3(-0.5f, 1.42f, 2.1f));
            var exit = Empty("ExitPoint", cabinGo, new Vector3(-1.9f, 0.5f, 2.2f));

            // Руль: обод из 12 брусков + ступица + две спицы
            var wheel = Empty("SteeringWheel", cabinGo, new Vector3(-0.5f, 1.05f, 2.38f));
            const int rimSegs = 12;
            const float rimR = 0.17f;
            for (int i = 0; i < rimSegs; i++)
            {
                float a = i * Mathf.PI * 2f / rimSegs;
                var seg = Box("Rim", wheel, new Vector3(Mathf.Cos(a) * rimR, Mathf.Sin(a) * rimR, 0f),
                    new Vector3(0.075f, 0.03f, 0.03f), Dark, false, new Vector3(0, 0, a * Mathf.Rad2Deg + 90f));
            }
            Box("Hub", wheel, Vector3.zero, new Vector3(0.07f, 0.07f, 0.04f), Chrome, false);
            Box("SpokeH", wheel, Vector3.zero, new Vector3(0.34f, 0.025f, 0.025f), Dark, false);
            Box("SpokeV", wheel, new Vector3(0f, -0.08f, 0f), new Vector3(0.025f, 0.17f, 0.025f), Dark, false);
            Box("Column", cabinGo, new Vector3(-0.5f, 0.95f, 2.5f), new Vector3(0.08f, 0.08f, 0.35f), Dark, false, new Vector3(30f, 0, 0));

            // Приборы на козырьке: скорость, топливо, заряд
            Box("Gauges", cabinGo, new Vector3(-0.5f, 1.3f, 2.55f), new Vector3(0.62f, 0.2f, 0.18f), Dark, false);
            Transform Gauge(string name, float x, Color needleColor)
            {
                Cyl(name + "Face", cabinGo, new Vector3(x, 1.3f, 2.455f), new Vector3(0.15f, 0.005f, 0.15f), new Color(0.9f, 0.9f, 0.85f), false, new Vector3(90, 0, 0));
                var pivot = Empty(name + "Needle", cabinGo, new Vector3(x, 1.3f, 2.447f));
                Box("Needle", pivot, new Vector3(0, 0.03f, 0), new Vector3(0.008f, 0.06f, 0.004f), needleColor, false);
                Box("NeedleHub", pivot, Vector3.zero, new Vector3(0.015f, 0.015f, 0.006f), Dark, false);
                return pivot;
            }
            var speed = Gauge("Speed", -0.7f, new Color(0.9f, 0.1f, 0.1f));
            var fuel = Gauge("Fuel", -0.5f, new Color(0.95f, 0.5f, 0.05f));
            var charge = Gauge("Charge", -0.3f, new Color(0.95f, 0.85f, 0.1f));

            // Дверь водителя: триггер снаружи борта (F — сесть)
            var doorGo = new GameObject("DriverDoor");
            doorGo.transform.SetParent(cabinGo, false);
            doorGo.transform.localPosition = new Vector3(-1.25f, 1.25f, 2.2f);
            var bc = doorGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(0.35f, 1.6f, 1.3f);
            var dd = doorGo.AddComponent<DriverDoor>();
            SetRef(dd, "cabin", cabin);
            // Видимая панель двери и ручка
            Box("DoorPanel", cabinGo, new Vector3(-1.115f, 1.0f, 2.2f), new Vector3(0.03f, 0.75f, 1.2f), new Color(0.22f, 0.4f, 0.68f), false);
            Box("DoorHandle", cabinGo, new Vector3(-1.14f, 1.1f, 1.8f), new Vector3(0.04f, 0.04f, 0.15f), Chrome, false);

            SetRef(cabin, "truck", truck);
            SetRef(cabin, "seat", seat);
            SetRef(cabin, "exitPoint", exit);
            SetRef(cabin, "steeringWheel", wheel);
            SetRef(cabin, "speedNeedle", speed);
            SetRef(cabin, "fuelNeedle", fuel);
            SetRef(cabin, "chargeNeedle", charge);
            return cabin;
        }

        // ---------- Колёса ----------

        private class WheelSet
        {
            public WheelCollider[] colliders = new WheelCollider[4];
            public Transform[] visuals = new Transform[4];
        }

        private static WheelSet BuildWheels(Transform t)
        {
            var set = new WheelSet();
            // Порядок: передний левый, передний правый, задний левый, задний правый
            Vector3[] pos =
            {
                new Vector3(-1.22f, 0.3f, 2.5f), new Vector3(1.22f, 0.3f, 2.5f),
                new Vector3(-1.22f, 0.3f, -1.6f), new Vector3(1.22f, 0.3f, -1.6f)
            };
            string[] names = { "WheelFL", "WheelFR", "WheelRL", "WheelRR" };
            for (int i = 0; i < 4; i++)
            {
                var wcGo = new GameObject(names[i] + "Collider");
                wcGo.transform.SetParent(t, false);
                wcGo.transform.localPosition = pos[i];
                var wc = wcGo.AddComponent<WheelCollider>();
                wc.radius = 0.45f;
                wc.mass = 40f;
                wc.suspensionDistance = 0.28f;
                wc.wheelDampingRate = 0.5f;
                set.colliders[i] = wc;

                var vis = Empty(names[i], t, pos[i]);
                Cyl("Tire", vis, Vector3.zero, new Vector3(0.9f, 0.13f, 0.9f), Dark, false, new Vector3(0, 0, 90));
                Cyl("Hub", vis, Vector3.zero, new Vector3(0.5f, 0.14f, 0.5f), Chrome, false, new Vector3(0, 0, 90));
                set.visuals[i] = vis;
            }
            // Крылья над колёсами
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { 2.5f, -1.6f })
                    Box("Fender", t, new Vector3(side * 1.22f, 0.78f, z), new Vector3(0.36f, 0.05f, 1.1f), Body, false);
            return set;
        }

        // ---------- Задние двери ----------

        private static void BuildRearDoors(Transform t)
        {
            // Левая дверь: шарнир слева, панель идёт вправо; открывается на +100°
            MakeDoor(t, "RearDoorL", -1.08f, 0.54f, 100f);
            // Правая: шарнир справа, панель идёт влево; открывается на -100°
            MakeDoor(t, "RearDoorR", 1.08f, -0.54f, -100f);
        }

        private static void MakeDoor(Transform t, string name, float hingeX, float panelOffsetX, float openAngle)
        {
            var hinge = Empty(name, t, new Vector3(hingeX, 0f, -3.04f));
            var door = hinge.gameObject.AddComponent<HingedDoor>();
            SetString(door, "label", "задние двери");
            SetFloat(door, "openAngle", openAngle);
            Box("Panel", hinge, new Vector3(panelOffsetX, 1.475f, 0f), new Vector3(1.06f, 2.25f, 0.06f), Body, true);
            Box("Handle", hinge, new Vector3(panelOffsetX * 1.85f, 1.3f, -0.05f), new Vector3(0.04f, 0.2f, 0.04f), Chrome, false);
            Box("Stripe", hinge, new Vector3(panelOffsetX, 0.75f, -0.031f), new Vector3(1.06f, 0.18f, 0.005f), Accent, false);
        }

        // ---------- Ступенька и лестница на крышу ----------

        private static void BuildStepAndLadder(Transform t)
        {
            Box("Step", t, new Vector3(0f, -0.1f, -3.25f), new Vector3(1.6f, 0.1f, 0.5f), Chrome, true);
            Box("StepBracket", t, new Vector3(0f, 0.05f, -3.05f), new Vector3(1.4f, 0.1f, 0.06f), Dark, false);

            // Лестница с правой стороны у заднего края; вверх от земли до крыши
            var ladder = Empty("Ladder", t, new Vector3(1.17f, 0f, -2.75f));
            Box("RailA", ladder, new Vector3(0f, 1.2f, -0.17f), new Vector3(0.05f, 3.0f, 0.05f), Chrome, false);
            Box("RailB", ladder, new Vector3(0f, 1.2f, 0.17f), new Vector3(0.05f, 3.0f, 0.05f), Chrome, false);
            for (int i = 0; i < 9; i++)
                Box("Rung", ladder, new Vector3(0f, 0.1f + i * 0.3f, 0f), new Vector3(0.04f, 0.04f, 0.36f), Chrome, false);

            var zone = new GameObject("LadderZone");
            zone.transform.SetParent(t, false);
            zone.transform.localPosition = new Vector3(1.55f, 2.0f, -2.75f);
            var bc = zone.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(0.8f, 4.4f, 0.8f);
            zone.AddComponent<Ladder>();
        }

        // ---------- Разъёмы ----------

        private static void BuildPorts(Transform t)
        {
            MakePort(t, "PortFuel", ResourceType.Fuel, "Горловина бака", new Vector3(1.14f, 0.85f, -0.2f), 1f, new Color(1f, 0.6f, 0.1f));
            MakePort(t, "PortWater", ResourceType.CleanWater, "Заливная горловина (вода)", new Vector3(1.14f, 0.85f, 0.9f), 1f, new Color(0.3f, 0.7f, 1f));
            MakePort(t, "PortCharge", ResourceType.Charge, "Розетка зарядки", new Vector3(-1.14f, 0.85f, -2.3f), -1f, new Color(1f, 0.95f, 0.2f));
            MakePort(t, "PortDrain", ResourceType.DirtyWater, "Сливной патрубок", new Vector3(-1.14f, 0.85f, -1.2f), -1f, new Color(0.7f, 0.4f, 0.8f));
        }

        private static void MakePort(Transform t, string name, ResourceType res, string label, Vector3 pos, float side, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.14f, 0.28f, 0.28f);
            Box("Plate", go.transform, Vector3.zero, new Vector3(0.03f, 0.24f, 0.24f), Dark, false);
            Cyl("Cap", go.transform, new Vector3(side * 0.03f, 0f, 0f), new Vector3(0.16f, 0.025f, 0.16f), color, false, new Vector3(0, 0, 90));
            var port = go.AddComponent<TruckPort>();
            SetEnum(port, "resource", (int)res);
            SetString(port, "label", label);
        }

        // ---------- Свет ----------

        private static void BuildLights(Transform t, out Light[] headlights, out Renderer[] lenses, out Light interior)
        {
            var list = new System.Collections.Generic.List<Light>();
            var lensList = new System.Collections.Generic.List<Renderer>();
            foreach (float side in new[] { -1f, 1f })
            {
                var lens = Box("Headlamp", t, new Vector3(side * 0.7f, 0.8f, 3.71f), new Vector3(0.28f, 0.16f, 0.04f), new Color(0.75f, 0.75f, 0.7f), false);
                lensList.Add(lens.GetComponent<Renderer>());
                var lg = new GameObject("Headlight");
                lg.transform.SetParent(t, false);
                lg.transform.localPosition = new Vector3(side * 0.7f, 0.85f, 3.8f);
                lg.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 55f;
                l.spotAngle = 65f;
                l.intensity = 6f;
                l.color = new Color(1f, 0.96f, 0.85f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                list.Add(l);
            }
            headlights = list.ToArray();
            lenses = lensList.ToArray();

            var il = new GameObject("InteriorLight");
            il.transform.SetParent(t, false);
            il.transform.localPosition = new Vector3(0f, 2.35f, -0.8f);
            interior = il.AddComponent<Light>();
            interior.type = LightType.Point;
            interior.range = 6f;
            interior.intensity = 2.2f;
            interior.color = new Color(1f, 0.93f, 0.8f);
            interior.shadows = LightShadows.None;
            interior.enabled = false;
            Box("InteriorLamp", t, new Vector3(0f, 2.55f, -0.8f), new Vector3(0.5f, 0.04f, 0.15f), Color.white, false, default, true);
        }

        // ---------- Сетки сборки ----------

        private static void BuildGrids(Transform t)
        {
            MakeGrid(t, "FloorGrid", PlacementSurface.Floor, new Vector3(0f, 0.36f, -0.8f));
            MakeGrid(t, "RoofGrid", PlacementSurface.Roof, new Vector3(0f, 2.66f, -0.8f));
        }

        private static void MakeGrid(Transform t, string name, PlacementSurface surface, Vector3 originPos)
        {
            var origin = Empty(name + "Origin", t, originPos);
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            var grid = go.AddComponent<TruckGrid>();
            SetEnum(grid, "surface", (int)surface);
            SetRef(grid, "gridOrigin", origin);
        }
    }
}

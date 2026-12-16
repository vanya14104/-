using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static TruckCamper.EditorTools.BuilderUtil;

namespace TruckCamper.EditorTools
{
    /// <summary>Где стоят старт и грузовик, чтобы сборщик игрока знал, куда поставить героя.</summary>
    public class WorldRefs
    {
        public Vector3 truckPos;
        public Quaternion truckRot;
        public Vector3 playerPos;
        public float playerYaw;
    }

    /// <summary>Строит мир: холмистый террейн, извилистую дорогу-петлю, деревья, камни, столбы, знаки и станции.</summary>
    public static class WorldBuilder
    {
        private const float WorldSize = 500f;
        private const float WorldHeight = 60f;
        private const int HeightRes = 257;
        private const int AlphaRes = 256;
        private const float RoadHalfWidth = 4f;
        private const int SamplesPerSegment = 24;

        private static readonly Color Concrete = new Color(0.6f, 0.6f, 0.58f);
        private static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);
        private static readonly Color Wood = new Color(0.5f, 0.36f, 0.22f);

        // Данные дороги
        private static Vector3[] samples;       // XZ-центры (y — высота дороги)
        private static float[] roadH;
        private static Vector3[] tangents;
        private static TerrainData builtData;

        private class Pad
        {
            public Vector2 center;
            public float radius;
            public float height;
        }
        private static readonly List<Pad> pads = new List<Pad>();

        // ---------- Вход ----------

        public static WorldRefs Build(GameData d, Transform worldRoot)
        {
            Random.InitState(20250101);
            pads.Clear();
            var refs = new WorldRefs();

            BuildRoadPath();
            PlanPads();
            var terrain = BuildTerrain(worldRoot);
            BuildRoadMesh(worldRoot);
            BuildBase(d, worldRoot, refs);
            BuildStations(d, worldRoot);
            BuildProps(worldRoot, terrain);
            return refs;
        }

        // ---------- Путь дороги ----------

        private static float BaseHeight(float x, float z)
        {
            float n = 0.6f * Mathf.PerlinNoise(x * 0.011f + 100f, z * 0.011f + 100f)
                    + 0.3f * Mathf.PerlinNoise(x * 0.028f + 7f, z * 0.028f + 7f)
                    + 0.1f * Mathf.PerlinNoise(x * 0.07f + 33f, z * 0.07f + 33f);
            float h = 4f + 34f * (n - 0.3f);
            h = Mathf.Max(h, 1.5f);
            // Края мира — горы-стены
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            h += 22f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(205f, 245f, edge));
            return Mathf.Min(h, WorldHeight - 4f);
        }

        private static void BuildRoadPath()
        {
            const int ctrl = 16;
            var pts = new Vector3[ctrl];
            for (int k = 0; k < ctrl; k++)
            {
                float a = k * Mathf.PI * 2f / ctrl;
                float r = 140f + 38f * Mathf.Sin(2f * a + 0.7f) + 18f * Mathf.Sin(5f * a);
                pts[k] = new Vector3(r * Mathf.Cos(a), 0f, r * Mathf.Sin(a));
            }

            var list = new List<Vector3>();
            for (int k = 0; k < ctrl; k++)
            {
                Vector3 p0 = pts[(k + ctrl - 1) % ctrl], p1 = pts[k], p2 = pts[(k + 1) % ctrl], p3 = pts[(k + 2) % ctrl];
                for (int s = 0; s < SamplesPerSegment; s++)
                {
                    float t = s / (float)SamplesPerSegment;
                    float t2 = t * t, t3 = t2 * t;
                    Vector3 p = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    list.Add(p);
                }
            }
            int n = list.Count;
            samples = list.ToArray();

            // Высота дороги: холмы вдоль оси, сглаженные, чтобы уклоны были мягкими
            roadH = new float[n];
            for (int i = 0; i < n; i++) roadH[i] = BaseHeight(samples[i].x, samples[i].z);
            for (int pass = 0; pass < 4; pass++)
            {
                var tmp = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f;
                    for (int k = -6; k <= 6; k++) sum += roadH[(i + k + n) % n];
                    tmp[i] = sum / 13f;
                }
                roadH = tmp;
            }
            tangents = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = samples[(i + 1) % n] - samples[(i + n - 1) % n];
                dir.y = 0f;
                tangents[i] = dir.normalized;
                samples[i].y = roadH[i];
            }
        }

        private static Vector3 Right(int i) => new Vector3(tangents[i].z, 0f, -tangents[i].x);

        private static void NearestSample(float x, float z, out int index, out float dist)
        {
            float best = float.MaxValue;
            int bi = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float dx = samples[i].x - x, dz = samples[i].z - z;
                float dd = dx * dx + dz * dz;
                if (dd < best) { best = dd; bi = i; }
            }
            index = bi;
            dist = Mathf.Sqrt(best);
        }

        // ---------- Площадки (станции и база) ----------

        // Позиции станций вдоль петли (доля пути) и сторона дороги
        private struct StationPlan { public string name; public float frac; public float side; public float offset; }

        private static readonly StationPlan[] stationPlans =
        {
            new StationPlan { name = "FuelStation", frac = 0.12f, side = 1f, offset = 19f },
            new StationPlan { name = "ChargeStation", frac = 0.30f, side = -1f, offset = 19f },
            new StationPlan { name = "WaterPump", frac = 0.52f, side = 1f, offset = 19f },
            new StationPlan { name = "DrainSpot", frac = 0.72f, side = -1f, offset = 19f },
        };

        private static Vector3 PlanPoint(float frac, float side, float offset, out int idx)
        {
            idx = Mathf.RoundToInt(frac * samples.Length) % samples.Length;
            return samples[idx] + Right(idx) * side * offset;
        }

        private static void PlanPads()
        {
            foreach (var plan in stationPlans)
            {
                var c = PlanPoint(plan.frac, plan.side, plan.offset, out int idx);
                pads.Add(new Pad { center = new Vector2(c.x, c.z), radius = 11f, height = roadH[idx] });
            }
            var b = PlanPoint(0f, 1f, 58f, out int bi);
            pads.Add(new Pad { center = new Vector2(b.x, b.z), radius = 44f, height = roadH[bi] });
        }

        // ---------- Террейн ----------

        private static Terrain BuildTerrain(Transform worldRoot)
        {
            var td = new TerrainData { heightmapResolution = HeightRes };
            td.size = new Vector3(WorldSize, WorldHeight, WorldSize);

            var heights = new float[HeightRes, HeightRes];
            for (int zi = 0; zi < HeightRes; zi++)
                for (int xi = 0; xi < HeightRes; xi++)
                {
                    float x = -WorldSize * 0.5f + xi / (float)(HeightRes - 1) * WorldSize;
                    float z = -WorldSize * 0.5f + zi / (float)(HeightRes - 1) * WorldSize;
                    float h = BaseHeight(x, z);

                    NearestSample(x, z, out int idx, out float dist);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoadHalfWidth + 2f, RoadHalfWidth + 26f, dist));
                    h = Mathf.Lerp(roadH[idx] - 0.12f, h, t);

                    foreach (var pad in pads)
                    {
                        float pd = Vector2.Distance(new Vector2(x, z), pad.center);
                        float pt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pad.radius, pad.radius + 12f, pd));
                        h = Mathf.Lerp(pad.height - 0.1f, h, pt);
                    }
                    heights[zi, xi] = Mathf.Clamp01(h / WorldHeight);
                }
            td.SetHeights(0, 0, heights);

            // Слои: трава и земля
            var grass = MakeLayer("Grass", new Color(0.28f, 0.46f, 0.2f));
            var dirt = MakeLayer("Dirt", new Color(0.46f, 0.37f, 0.26f));
            td.terrainLayers = new[] { grass, dirt };
            td.alphamapResolution = AlphaRes;
            var maps = new float[AlphaRes, AlphaRes, 2];
            for (int zi = 0; zi < AlphaRes; zi++)
                for (int xi = 0; xi < AlphaRes; xi++)
                {
                    float x = -WorldSize * 0.5f + (xi + 0.5f) / AlphaRes * WorldSize;
                    float z = -WorldSize * 0.5f + (zi + 0.5f) / AlphaRes * WorldSize;
                    NearestSample(x, z, out _, out float dist);
                    float dirtAmount = 1f - Mathf.InverseLerp(RoadHalfWidth + 1f, RoadHalfWidth + 7f, dist);
                    foreach (var pad in pads)
                    {
                        float pd = Vector2.Distance(new Vector2(x, z), pad.center);
                        dirtAmount = Mathf.Max(dirtAmount, 1f - Mathf.InverseLerp(pad.radius, pad.radius + 6f, pd));
                    }
                    // Пятна земли просто для разнообразия
                    float patch = Mathf.PerlinNoise(x * 0.05f + 50f, z * 0.05f + 50f);
                    dirtAmount = Mathf.Max(dirtAmount, Mathf.Clamp01((patch - 0.62f) * 4f) * 0.7f);
                    dirtAmount = Mathf.Clamp01(dirtAmount);
                    maps[zi, xi, 0] = 1f - dirtAmount;
                    maps[zi, xi, 1] = dirtAmount;
                }
            td.SetAlphamaps(0, 0, maps);

            string tdPath = "Assets/Generated/TerrainData.asset";
            AssetDatabase.DeleteAsset(tdPath);
            AssetDatabase.CreateAsset(td, tdPath);
            builtData = td;

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(-WorldSize * 0.5f, 0f, -WorldSize * 0.5f);
            var terrain = go.GetComponent<Terrain>();
            var tmat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/TerrainLit.mat");
            if (tmat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                if (shader != null)
                {
                    tmat = new Material(shader);
                    AssetDatabase.CreateAsset(tmat, $"{MaterialsDir}/TerrainLit.mat");
                }
            }
            if (tmat != null) terrain.materialTemplate = tmat;
            terrain.drawInstanced = true;
            return terrain;
        }

        private static TerrainLayer MakeLayer(string name, Color color)
        {
            string texPath = $"Assets/Generated/{name}Tex.asset";
            string layerPath = $"Assets/Generated/{name}Layer.terrainlayer";
            AssetDatabase.DeleteAsset(texPath);
            AssetDatabase.DeleteAsset(layerPath);

            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(name.GetHashCode());
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float v = 1f + ((float)rng.NextDouble() - 0.5f) * 0.18f + (Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.5f) * 0.2f;
                    tex.SetPixel(x, y, new Color(color.r * v, color.g * v, color.b * v, 1f));
                }
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, texPath);

            var layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(8f, 8f), smoothness = 0f };
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
        }

        // ---------- Дорога ----------

        private static void BuildRoadMesh(Transform worldRoot)
        {
            int n = samples.Length;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = samples[i] + Vector3.up * 0.08f;
                Vector3 r = Right(i);
                verts.Add(p - r * RoadHalfWidth);
                verts.Add(p + r * RoadHalfWidth);
                uvs.Add(new Vector2(0f, dist / 8f));
                uvs.Add(new Vector2(1f, dist / 8f));
                dist += Vector3.Distance(samples[i], samples[(i + 1) % n]);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = ((i + 1) % n) * 2;
                // a: левая, a+1: правая текущего; b, b+1 — следующего
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }
            var mesh = new Mesh { name = "RoadMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveMesh(mesh, "Assets/Generated/RoadMesh.asset");

            var road = new GameObject("Road");
            road.transform.SetParent(worldRoot, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            road.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.17f, 0.17f, 0.19f), false, 0.05f);
            road.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Пунктир по центру
            var dv = new List<Vector3>();
            var dt = new List<int>();
            for (int i = 0; i < n; i += 4)
            {
                int j = (i + 2) % n;
                Vector3 p0 = samples[i] + Vector3.up * 0.1f, p1 = samples[j] + Vector3.up * 0.1f;
                Vector3 r0 = Right(i) * 0.12f, r1 = Right(j) * 0.12f;
                int bi = dv.Count;
                dv.Add(p0 - r0); dv.Add(p0 + r0); dv.Add(p1 - r1); dv.Add(p1 + r1);
                dt.Add(bi); dt.Add(bi + 2); dt.Add(bi + 1);
                dt.Add(bi + 1); dt.Add(bi + 2); dt.Add(bi + 3);
            }
            var dm = new Mesh { name = "RoadDashes" };
            dm.SetVertices(dv);
            dm.SetTriangles(dt, 0);
            dm.RecalculateNormals();
            SaveMesh(dm, "Assets/Generated/RoadDashes.asset");
            var dash = new GameObject("RoadDashes");
            dash.transform.SetParent(worldRoot, false);
            dash.AddComponent<MeshFilter>().sharedMesh = dm;
            dash.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.9f, 0.88f, 0.7f), false, 0.05f);
        }

        private static void SaveMesh(Mesh mesh, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        // ---------- Высота земли ----------

        private static float GroundY(float x, float z)
        {
            // Берём высоту из карты высот (она уже записана в TerrainData)
            var td = builtData;
            if (td == null) return 0f;
            return td.GetInterpolatedHeight((x + WorldSize * 0.5f) / WorldSize, (z + WorldSize * 0.5f) / WorldSize);
        }

        // ---------- База: старт, магазин, приём лома, свалка ----------

        private static void BuildBase(GameData d, Transform worldRoot, WorldRefs refs)
        {
            var b = PlanPoint(0f, 1f, 58f, out int idx);
            float y = roadH[idx];
            var root = Empty("Base", worldRoot, new Vector3(b.x, y, b.z));
            // Фасад базы (-Z) смотрит на дорогу, поэтому +Z направлен от дороги
            root.rotation = Quaternion.LookRotation(Right(idx), Vector3.up);

            BuildShop(d, root, new Vector3(0f, 0f, 0f));
            BuildScrapYard(root, new Vector3(21f, 0f, 4f));
            BuildJunkyard(d, root, new Vector3(-24f, 0f, 6f));

            // Старт: грузовик на дороге, игрок рядом
            Vector3 roadPos = samples[idx];
            Vector3 laneOffset = Right(idx) * 1.5f;
            refs.truckPos = roadPos + laneOffset + Vector3.up * 0.5f;
            refs.truckRot = Quaternion.LookRotation(tangents[idx], Vector3.up);
            Vector3 playerPos = roadPos + Right(idx) * 4.5f - tangents[idx] * 2f;
            refs.playerPos = new Vector3(playerPos.x, roadH[idx] + 0.3f, playerPos.z);
            refs.playerYaw = Quaternion.LookRotation(-Right(idx)).eulerAngles.y;
        }

        private static void BuildShop(GameData d, Transform parent, Vector3 pos)
        {
            var shop = Empty("Shop", parent, pos);
            Color wall = new Color(0.78f, 0.74f, 0.66f);
            Box("Floor", shop, new Vector3(0f, 0.06f, 0f), new Vector3(11f, 0.12f, 7f), Concrete, true);
            Box("BackWall", shop, new Vector3(0f, 1.6f, 3.4f), new Vector3(11f, 3.2f, 0.2f), wall, true);
            Box("WallL", shop, new Vector3(-5.4f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 7f), wall, true);
            Box("WallR", shop, new Vector3(5.4f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 7f), wall, true);
            Box("Roof", shop, new Vector3(0f, 3.3f, 0f), new Vector3(11.4f, 0.2f, 7.4f), new Color(0.55f, 0.2f, 0.18f), true);
            // Прилавок спереди (низкий, чтобы можно было заходить сбоку)
            Box("Counter", shop, new Vector3(0f, 0.55f, -2.2f), new Vector3(6f, 1.0f, 0.5f), Wood, true);
            Box("SignBoard", shop, new Vector3(0f, 3.9f, -3.5f), new Vector3(5f, 0.9f, 0.15f), new Color(0.15f, 0.3f, 0.5f), false);
            Label(shop, "МАГАЗИН", new Vector3(0f, 3.9f, -3.6f), 0.14f, Color.white);

            var lightGo = new GameObject("ShopLight");
            lightGo.transform.SetParent(shop, false);
            lightGo.transform.localPosition = new Vector3(0f, 3f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 10f; l.intensity = 2.5f; l.color = new Color(1f, 0.92f, 0.78f);

            // Товары: три полки у задней стены
            string[] ids =
            {
                "Brus", "Plywood", "Screws", "Pipe", "Hose", "Wire",
                "Mattress", "Sink", "WaterTank", "DrainTank", "Battery", "SolarPanel",
                "Stove", "Lamp", "Screwdriver", "Wrench", "Hammer"
            };
            float[] rowY = { 0.45f, 1.35f, 2.25f };
            foreach (float ry in rowY)
                Box("Shelf", shop, new Vector3(0f, ry, 2.85f), new Vector3(10.4f, 0.06f, 1.1f), Wood, true);
            for (int i = 0; i < ids.Length; i++)
            {
                int row = i / 6, col = i % 6;
                var def = d.Item(ids[i]);
                float shelfTop = rowY[row] + 0.03f;
                var go = Empty("Shop_" + ids[i], shop, new Vector3(-4.5f + col * 1.8f, shelfTop + Mathf.Max(def.size.y, 0.2f) * 0.5f, 2.85f));
                var si = go.gameObject.AddComponent<ShopItem>();
                SetRef(si, "item", def);
                int count = def.stackable ? 10 : 1;
                SetFloat(si, "price", def.shopPrice);
                var so = new SerializedObject(si);
                so.FindProperty("purchaseCount").intValue = count;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildScrapYard(Transform parent, Vector3 pos)
        {
            var yard = Empty("ScrapYard", parent, pos);
            Color metal = new Color(0.3f, 0.45f, 0.35f);
            Box("Bottom", yard, new Vector3(0f, 0.1f, 0f), new Vector3(3.2f, 0.2f, 2.2f), metal, true);
            Box("WallA", yard, new Vector3(0f, 0.6f, 1.0f), new Vector3(3.2f, 1.0f, 0.15f), metal, true);
            Box("WallB", yard, new Vector3(0f, 0.6f, -1.0f), new Vector3(3.2f, 1.0f, 0.15f), metal, true);
            Box("WallC", yard, new Vector3(1.5f, 0.6f, 0f), new Vector3(0.15f, 1.0f, 2.2f), metal, true);
            Box("WallD", yard, new Vector3(-1.5f, 0.6f, 0f), new Vector3(0.15f, 1.0f, 2.2f), metal, true);
            var zoneGo = new GameObject("SellZone");
            zoneGo.transform.SetParent(yard, false);
            zoneGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            var bc = zoneGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(2.8f, 1.2f, 1.8f);
            zoneGo.AddComponent<ScrapReceiver>();

            Box("Post", yard, new Vector3(-1.9f, 1.5f, -1.4f), new Vector3(0.15f, 3f, 0.15f), Dark, false);
            Box("Board", yard, new Vector3(-1.9f, 3.0f, -1.5f), new Vector3(3.2f, 0.8f, 0.1f), new Color(0.8f, 0.55f, 0.1f), false);
            Label(yard, "ПРИЁМ ЛОМА", new Vector3(-1.9f, 3.0f, -1.6f), 0.12f, Color.black);
        }

        private static void BuildJunkyard(GameData d, Transform parent, Vector3 pos)
        {
            var yard = Empty("Junkyard", parent, pos);
            Cyl("Ground", yard, new Vector3(0f, 0.03f, 0f), new Vector3(24f, 0.03f, 24f), new Color(0.38f, 0.3f, 0.22f), false);

            var spawner = yard.gameObject.AddComponent<JunkSpawner>();
            SetRef(spawner, "table", d.junk);
            SetFloat(spawner, "radius", 11f);

            // Кузова-развалюхи по периметру
            Color[] rust = { new Color(0.45f, 0.25f, 0.18f), new Color(0.3f, 0.35f, 0.4f), new Color(0.5f, 0.45f, 0.3f) };
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + 0.3f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 14f, 0f, Mathf.Sin(a) * 14f);
                var car = Empty("Wreck", yard, p, new Vector3(0f, Random.Range(0f, 360f), Random.Range(-6f, 6f)));
                Color c = rust[i % rust.Length];
                Box("Body", car, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.8f, 4.2f), c, true);
                Box("Cabin", car, new Vector3(0f, 1.2f, -0.2f), new Vector3(1.7f, 0.6f, 2f), c * 0.8f, true);
            }
            // Покрышки и бочки
            for (int i = 0; i < 12; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(12f, 15f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
                if (i % 2 == 0) Cyl("Tyre", yard, p, new Vector3(0.7f, 0.15f, 0.7f), Dark, true);
                else Cyl("Barrel", yard, p + Vector3.up * 0.3f, new Vector3(0.6f, 0.45f, 0.6f), new Color(0.6f, 0.2f, 0.15f), true);
            }
            var post = Box("Post", yard, new Vector3(0f, 1.5f, -12f), new Vector3(0.15f, 3f, 0.15f), Dark, false);
            Box("Board", yard, new Vector3(0f, 3.1f, -12f), new Vector3(3.4f, 0.8f, 0.1f), new Color(0.5f, 0.3f, 0.12f), false);
            Label(yard, "СВАЛКА", new Vector3(0f, 3.1f, -12.1f), 0.14f, Color.white);
        }

        // ---------- Станции ----------

        private static void BuildStations(GameData d, Transform worldRoot)
        {
            foreach (var plan in stationPlans)
            {
                var c = PlanPoint(plan.frac, plan.side, plan.offset, out int idx);
                var root = Empty(plan.name, worldRoot, new Vector3(c.x, roadH[idx], c.z));
                root.rotation = Quaternion.LookRotation(-Right(idx) * plan.side, Vector3.up);
                var def = d.stations[plan.name];
                Box("Slab", root, new Vector3(0f, 0.06f, 0f), new Vector3(12f, 0.12f, 9f), Concrete, true);
                switch (plan.name)
                {
                    case "FuelStation": BuildFuel(root, def); break;
                    case "ChargeStation": BuildCharge(root, def); break;
                    case "WaterPump": BuildWater(root, def); break;
                    default: BuildDrain(root, def); break;
                }
            }
        }

        private static ServiceStation MakeStationObject(Transform parent, StationDefinition def, Vector3 pos, Vector3 size, Color color)
        {
            var body = Box("Pump", parent, pos + new Vector3(0f, size.y * 0.5f + 0.12f, 0f), size, color, true);
            var hose = Empty("HoseStart", body.transform, new Vector3(0.6f, 0.1f, 0.3f));
            var ss = body.AddComponent<ServiceStation>();
            SetRef(ss, "definition", def);
            SetRef(ss, "hoseStart", hose);
            return ss;
        }

        private static void Canopy(Transform root, Color roofColor, float height)
        {
            foreach (float sx in new[] { -4.8f, 4.8f })
                foreach (float sz in new[] { -3.2f, 3.2f })
                    Box("Post", root, new Vector3(sx, height * 0.5f, sz), new Vector3(0.3f, height, 0.3f), Color.white, true);
            Box("CanopyRoof", root, new Vector3(0f, height + 0.15f, 0f), new Vector3(10.6f, 0.3f, 7.4f), roofColor, true);
            var l = new GameObject("CanopyLight");
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0f, height - 0.4f, 0f);
            var lg = l.AddComponent<Light>();
            lg.type = LightType.Point; lg.range = 12f; lg.intensity = 2f; lg.color = new Color(1f, 0.95f, 0.85f);
        }

        private static void StationSign(Transform root, string text, Color color)
        {
            Box("SignPole", root, new Vector3(-5.5f, 3.2f, -3.8f), new Vector3(0.3f, 6.4f, 0.3f), Dark, false);
            Box("SignBoard", root, new Vector3(-5.5f, 6.2f, -3.8f), new Vector3(3.2f, 1.1f, 0.2f), color, false);
            // Станция смотрит на дорогу (+Z): читаем с дороги
            Label(root, text, new Vector3(-5.5f, 6.2f, -3.68f), 0.13f, Color.white, 180f);
            Label(root, text, new Vector3(-5.5f, 6.2f, -3.92f), 0.13f, Color.white, 0f);
        }

        private static void BuildFuel(Transform root, StationDefinition def)
        {
            Canopy(root, new Color(0.8f, 0.2f, 0.15f), 4.2f);
            MakeStationObject(root, def, new Vector3(0f, 0f, -2.4f), new Vector3(0.8f, 1.7f, 0.55f), new Color(0.85f, 0.45f, 0.1f));
            Box("PumpScreen", root, new Vector3(0f, 1.5f, -2.11f), new Vector3(0.5f, 0.3f, 0.02f), new Color(0.1f, 0.4f, 0.2f), false, default, true);
            StationSign(root, "ТОПЛИВО", new Color(0.8f, 0.2f, 0.15f));
        }

        private static void BuildCharge(Transform root, StationDefinition def)
        {
            Canopy(root, new Color(0.15f, 0.3f, 0.55f), 4.2f);
            MakeStationObject(root, def, new Vector3(0f, 0f, -2.4f), new Vector3(0.6f, 1.6f, 0.4f), new Color(0.9f, 0.85f, 0.15f));
            Box("ChargeLED", root, new Vector3(0f, 1.5f, -2.19f), new Vector3(0.3f, 0.12f, 0.02f), new Color(0.2f, 1f, 0.4f), false, default, true);
            StationSign(root, "ЗАРЯДКА", new Color(0.15f, 0.3f, 0.55f));
        }

        private static void BuildWater(Transform root, StationDefinition def)
        {
            MakeStationObject(root, def, new Vector3(0f, 0f, -2.4f), new Vector3(0.5f, 1.3f, 0.5f), new Color(0.25f, 0.55f, 0.85f));
            // Водонапорная башня-бак
            foreach (float sx in new[] { -0.7f, 0.7f })
                foreach (float sz in new[] { -0.7f, 0.7f })
                    Box("Leg", root, new Vector3(-3.5f + sx, 2.5f, -2.4f + sz), new Vector3(0.15f, 5f, 0.15f), Wood, false);
            Cyl("Tank", root, new Vector3(-3.5f, 5.8f, -2.4f), new Vector3(2.6f, 1.2f, 2.6f), new Color(0.3f, 0.5f, 0.75f), false);
            StationSign(root, "ВОДА", new Color(0.2f, 0.45f, 0.75f));
        }

        private static void BuildDrain(Transform root, StationDefinition def)
        {
            // Люк в бетоне и колонка слива
            Cyl("Manhole", root, new Vector3(0f, 0.13f, -2.4f), new Vector3(1.4f, 0.02f, 1.4f), new Color(0.2f, 0.2f, 0.22f), false);
            MakeStationObject(root, def, new Vector3(0f, 0f, -2.4f), new Vector3(0.6f, 1.1f, 0.6f), new Color(0.55f, 0.35f, 0.65f));
            StationSign(root, "СЛИВ", new Color(0.5f, 0.3f, 0.6f));
        }

        // ---------- Подпись (TextMesh) ----------

        public static GameObject Label(Transform parent, string text, Vector3 localPos, float charSize, Color color, float yaw = 0f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // TextMesh читается, если смотреть вдоль +Z (камера со стороны -Z)
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.color = color;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            var mr = go.GetComponent<MeshRenderer>();
            if (font != null) mr.sharedMaterial = font.material;
            return go;
        }

        // ---------- Декор: деревья, камни, столбы, знаки ----------

        private static bool FarFromAll(float x, float z, float roadClear, float padExtra)
        {
            NearestSample(x, z, out _, out float dist);
            if (dist < roadClear) return false;
            foreach (var pad in pads)
                if (Vector2.Distance(new Vector2(x, z), pad.center) < pad.radius + padExtra) return false;
            return true;
        }

        private static void BuildProps(Transform worldRoot, Terrain terrain)
        {
            var props = Empty("Props", worldRoot, Vector3.zero);
            Color trunk = new Color(0.35f, 0.24f, 0.15f);
            Color[] leaves = { new Color(0.15f, 0.38f, 0.17f), new Color(0.2f, 0.45f, 0.2f), new Color(0.12f, 0.32f, 0.2f) };

            int trees = 0, attempts = 0;
            while (trees < 260 && attempts < 3000)
            {
                attempts++;
                float x = Random.Range(-235f, 235f), z = Random.Range(-235f, 235f);
                if (!FarFromAll(x, z, 12f, 6f)) continue;
                float y = GroundY(x, z);
                if (y > WorldHeight - 12f) continue;
                float s = Random.Range(0.8f, 1.5f);
                var tree = Empty("Tree", props, new Vector3(x, y, z), new Vector3(0f, Random.Range(0f, 360f), 0f));
                Cyl("Trunk", tree, new Vector3(0f, 1.2f * s, 0f), new Vector3(0.35f * s, 1.2f * s, 0.35f * s), trunk, true);
                Color lc = leaves[Random.Range(0, leaves.Length)];
                Prim(PrimitiveType.Sphere, "Crown", tree, new Vector3(0f, 3.0f * s, 0f), new Vector3(2.6f * s, 2.4f * s, 2.6f * s), lc, false);
                Prim(PrimitiveType.Sphere, "Crown2", tree, new Vector3(0.2f * s, 4.1f * s, 0f), new Vector3(1.8f * s, 1.7f * s, 1.8f * s), lc * 1.1f, false);
                trees++;
            }

            int rocks = 0; attempts = 0;
            while (rocks < 90 && attempts < 2000)
            {
                attempts++;
                float x = Random.Range(-235f, 235f), z = Random.Range(-235f, 235f);
                if (!FarFromAll(x, z, 8f, 4f)) continue;
                float y = GroundY(x, z);
                float s = Random.Range(0.6f, 2.2f);
                float g = Random.Range(0.4f, 0.55f);
                Prim(PrimitiveType.Sphere, "Rock", props, new Vector3(x, y + s * 0.2f, z), new Vector3(s * 1.4f, s * 0.9f, s * 1.1f),
                    new Color(g, g, g * 1.05f), true, new Vector3(Random.Range(-10f, 10f), Random.Range(0f, 360f), 0f));
                rocks++;
            }

            // Столбы ЛЭП вдоль дороги и знаки
            int n = samples.Length;
            for (int i = 0; i < n; i += 22)
            {
                float side = (i / 22) % 2 == 0 ? 1f : -1f;
                Vector3 p = samples[i] + Right(i) * side * 7.5f;
                float y = GroundY(p.x, p.z);
                var pole = Empty("Pole", props, new Vector3(p.x, y, p.z), new Vector3(0f, Quaternion.LookRotation(tangents[i]).eulerAngles.y, 0f));
                Cyl("Mast", pole, new Vector3(0f, 3.5f, 0f), new Vector3(0.22f, 3.5f, 0.22f), Wood, true);
                Box("Arm", pole, new Vector3(0f, 6.5f, 0f), new Vector3(2.2f, 0.12f, 0.12f), Wood, false);
                foreach (float ix in new[] { -0.9f, 0.9f })
                    Cyl("Insulator", pole, new Vector3(ix, 6.7f, 0f), new Vector3(0.1f, 0.1f, 0.1f), new Color(0.8f, 0.85f, 0.9f), false);
            }
            for (int i = 11; i < n; i += 66)
            {
                float side = ((i / 66) % 2 == 0) ? 1f : -1f;
                Vector3 p = samples[i] + Right(i) * side * 5.6f;
                float y = GroundY(p.x, p.z);
                var sign = Empty("Sign", props, new Vector3(p.x, y, p.z), new Vector3(0f, Quaternion.LookRotation(-tangents[i] * side).eulerAngles.y, 0f));
                Cyl("Pole", sign, new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 1.2f, 0.08f), Dark, true);
                bool warn = (i / 66) % 2 == 0;
                Box("Plate", sign, new Vector3(0f, 2.5f, 0f), new Vector3(0.9f, 0.9f, 0.05f), warn ? new Color(0.95f, 0.8f, 0.1f) : new Color(0.9f, 0.9f, 0.92f), false, new Vector3(0, 0, warn ? 45f : 0f));
                Label(sign, warn ? "!" : "60", new Vector3(0f, 2.5f, -0.04f), warn ? 0.18f : 0.12f, warn ? Color.black : new Color(0.7f, 0.1f, 0.1f));
            }
        }
    }
}

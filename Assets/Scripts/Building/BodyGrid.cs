using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Сетка кузова: хранит установленные модули, проверяет и выполняет установку/удаление.</summary>
    [DefaultExecutionOrder(-90)]
    public class BodyGrid : MonoBehaviour
    {
        public enum PlaceResult { Ok, OutOfBounds, Occupied, NotEnoughMaterials }

        public static BodyGrid Instance { get; private set; }

        [SerializeField] private GameSettings settings;
        [Tooltip("Центр пола кузова. Локальная ось Z — вдоль кузова, X — поперёк.")]
        [SerializeField] private Transform gridOrigin;

        private PlacedModule[,] cells;
        private readonly List<PlacedModule> modules = new List<PlacedModule>();

        public event Action Changed;

        public IReadOnlyList<PlacedModule> Modules => modules;
        public Transform Origin => gridOrigin;
        public int Width => settings.gridWidth;
        public int Height => settings.gridHeight;
        public float CellSize => settings.cellSize;

        private void Awake()
        {
            Instance = this;
            cells = new PlacedModule[Width, Height];
        }

        private void Start()
        {
            BuildFloorTiles();
            Refresh();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static Vector2Int FootprintSize(ModuleDefinition def, bool rotated)
        {
            return rotated ? new Vector2Int(def.size.y, def.size.x) : def.size;
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public PlacedModule GetAt(Vector2Int cell) => InBounds(cell) ? cells[cell.x, cell.y] : null;

        public bool HasModule(ModuleDefinition def)
        {
            foreach (var m in modules)
                if (m.Definition == def) return true;
            return false;
        }

        public PlaceResult CheckPlacement(ModuleDefinition def, Vector2Int origin, bool rotated, bool checkCost = true)
        {
            var size = FootprintSize(def, rotated);
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    var c = new Vector2Int(origin.x + x, origin.y + y);
                    if (!InBounds(c)) return PlaceResult.OutOfBounds;
                    if (cells[c.x, c.y] != null) return PlaceResult.Occupied;
                }
            }
            if (checkCost && !ResourceManager.Instance.Has(ResourceType.Materials, def.cost))
                return PlaceResult.NotEnoughMaterials;
            return PlaceResult.Ok;
        }

        /// <summary>Есть ли в кузове хоть одно свободное место для модуля (в любом повороте).</summary>
        public bool HasSpaceFor(ModuleDefinition def)
        {
            for (int r = 0; r < 2; r++)
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        if (CheckPlacement(def, new Vector2Int(x, y), r == 1, false) == PlaceResult.Ok)
                            return true;
            return false;
        }

        public PlacedModule TryPlace(ModuleDefinition def, Vector2Int origin, bool rotated)
        {
            if (CheckPlacement(def, origin, rotated) != PlaceResult.Ok) return null;
            ResourceManager.Instance.Add(ResourceType.Materials, -def.cost);
            return AddModule(def, origin, rotated);
        }

        /// <summary>Установка без оплаты (загрузка сохранения).</summary>
        public PlacedModule Restore(ModuleDefinition def, Vector2Int origin, bool rotated)
        {
            if (CheckPlacement(def, origin, rotated, false) != PlaceResult.Ok) return null;
            return AddModule(def, origin, rotated);
        }

        public void Remove(PlacedModule module, bool refund)
        {
            var size = module.Size;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    cells[module.Origin.x + x, module.Origin.y + y] = null;

            if (module.Visual != null) Destroy(module.Visual);
            modules.Remove(module);
            if (refund) ResourceManager.Instance.Add(ResourceType.Materials, module.Definition.cost);
            Refresh();
        }

        public void Clear()
        {
            foreach (var m in modules)
                if (m.Visual != null) Destroy(m.Visual);
            modules.Clear();
            Array.Clear(cells, 0, cells.Length);
            Refresh();
        }

        private PlacedModule AddModule(ModuleDefinition def, Vector2Int origin, bool rotated)
        {
            var module = new PlacedModule { Definition = def, Origin = origin, Rotated = rotated };
            var size = module.Size;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    cells[origin.x + x, origin.y + y] = module;

            module.SetVisual(CreateVisual(module), def.color);
            modules.Add(module);
            Refresh();
            return module;
        }

        private void Refresh()
        {
            if (ResourceManager.Instance != null) ResourceManager.Instance.RecalculateMax(modules);
            Changed?.Invoke();
        }

        // ---------- Геометрия ----------

        /// <summary>Локальный центр прямоугольника клеток (на уровне пола).</summary>
        public Vector3 FootprintLocalCenter(Vector2Int origin, Vector2Int size)
        {
            float z = (origin.x + (size.x - 1) / 2f - (Width - 1) / 2f) * CellSize;
            float x = (origin.y + (size.y - 1) / 2f - (Height - 1) / 2f) * CellSize;
            return new Vector3(x, 0f, z);
        }

        /// <summary>Клетка под лучом (может быть за пределами сетки).</summary>
        public bool TryGetCell(Ray ray, out Vector2Int cell)
        {
            cell = default;
            var plane = new Plane(gridOrigin.up, gridOrigin.position);
            if (!plane.Raycast(ray, out float dist)) return false;
            Vector3 local = gridOrigin.InverseTransformPoint(ray.GetPoint(dist));
            cell = new Vector2Int(
                Mathf.FloorToInt(local.z / CellSize + Width / 2f),
                Mathf.FloorToInt(local.x / CellSize + Height / 2f));
            return true;
        }

        private GameObject CreateVisual(PlacedModule module)
        {
            var def = module.Definition;
            var size = module.Size;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Module_" + def.displayName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(gridOrigin, false);
            go.transform.localPosition = FootprintLocalCenter(module.Origin, size) + Vector3.up * def.height * 0.5f;
            go.transform.localScale = new Vector3(
                size.y * CellSize - settings.moduleGap,
                def.height,
                size.x * CellSize - settings.moduleGap);
            if (settings.moduleMaterial != null)
                go.GetComponent<Renderer>().sharedMaterial = settings.moduleMaterial;
            return go;
        }

        /// <summary>Плитки пола — видно клетки сетки.</summary>
        private void BuildFloorTiles()
        {
            var parent = new GameObject("FloorTiles").transform;
            parent.SetParent(gridOrigin, false);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{x}_{y}";
                    Destroy(tile.GetComponent<Collider>());
                    tile.transform.SetParent(parent, false);
                    tile.transform.localPosition = FootprintLocalCenter(new Vector2Int(x, y), Vector2Int.one) + Vector3.up * 0.01f;
                    tile.transform.localScale = new Vector3(CellSize - 0.03f, 0.02f, CellSize - 0.03f);
                    var r = tile.GetComponent<Renderer>();
                    if (settings.moduleMaterial != null) r.sharedMaterial = settings.moduleMaterial;
                    var color = (x + y) % 2 == 0 ? settings.floorTileA : settings.floorTileB;
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", color);
                    block.SetColor("_Color", color);
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}

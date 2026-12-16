using UnityEngine;

namespace TruckCamper
{
    /// <summary>Сетка на полу кузова или на крыше: занятость клеток стройплощадками.</summary>
    public class TruckGrid : MonoBehaviour
    {
        public enum PlaceResult { Ok, OutOfBounds, Occupied }

        public static TruckGrid Floor { get; private set; }
        public static TruckGrid Roof { get; private set; }

        [SerializeField] private PlacementSurface surface;
        [Tooltip("Центр поверхности. Локальная ось Z — вдоль кузова, X — поперёк.")]
        [SerializeField] private Transform gridOrigin;

        private ConstructionSite[,] cells;

        public Transform Origin => gridOrigin;
        public PlacementSurface Surface => surface;
        public int Width => GameBootstrap.Settings.gridWidth;
        public int Height => GameBootstrap.Settings.gridHeight;
        public float CellSize => GameBootstrap.Settings.cellSize;

        private void Awake()
        {
            if (surface == PlacementSurface.Floor) Floor = this; else Roof = this;
            cells = new ConstructionSite[Width, Height];
        }

        private void OnDestroy()
        {
            if (Floor == this) Floor = null;
            if (Roof == this) Roof = null;
        }

        public static TruckGrid For(PlacementSurface s) => s == PlacementSurface.Floor ? Floor : Roof;

        public static Vector2Int Footprint(BlueprintDefinition def, bool rotated) =>
            rotated ? new Vector2Int(def.size.y, def.size.x) : def.size;

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public PlaceResult Check(BlueprintDefinition def, Vector2Int origin, bool rotated)
        {
            var size = Footprint(def, rotated);
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                {
                    var c = new Vector2Int(origin.x + x, origin.y + y);
                    if (!InBounds(c)) return PlaceResult.OutOfBounds;
                    if (cells[c.x, c.y] != null) return PlaceResult.Occupied;
                }
            return PlaceResult.Ok;
        }

        public void Register(ConstructionSite site)
        {
            var size = Footprint(site.Def, site.Rotated);
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    cells[site.Origin.x + x, site.Origin.y + y] = site;
        }

        public void Unregister(ConstructionSite site)
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (cells[x, y] == site) cells[x, y] = null;
        }

        /// <summary>Локальный центр прямоугольника клеток (на уровне поверхности).</summary>
        public Vector3 FootprintLocalCenter(Vector2Int origin, Vector2Int size)
        {
            float z = (origin.x + (size.x - 1) / 2f - (Width - 1) / 2f) * CellSize;
            float x = (origin.y + (size.y - 1) / 2f - (Height - 1) / 2f) * CellSize;
            return new Vector3(x, 0f, z);
        }

        /// <summary>Клетка под лучом (может быть вне сетки). false, если луч не пересекает плоскость близко.</summary>
        public bool TryGetCell(Ray ray, float maxDistance, out Vector2Int cell)
        {
            cell = default;
            var plane = new Plane(gridOrigin.up, gridOrigin.position);
            if (!plane.Raycast(ray, out float dist) || dist > maxDistance) return false;
            Vector3 local = gridOrigin.InverseTransformPoint(ray.GetPoint(dist));
            cell = new Vector2Int(
                Mathf.FloorToInt(local.z / CellSize + Width / 2f),
                Mathf.FloorToInt(local.x / CellSize + Height / 2f));
            return true;
        }
    }
}

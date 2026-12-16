using UnityEngine;

namespace TruckCamper
{
    public enum ModuleStatus
    {
        Working,
        Idle,
        NoPower,
        NoWater,
        NoResource,
        DirtyFull,
        MissingRequirement,
        Night
    }

    /// <summary>Модуль, установленный в сетку кузова.</summary>
    public class PlacedModule
    {
        public ModuleDefinition Definition;
        public Vector2Int Origin;
        public bool Rotated;
        public GameObject Visual;
        public ModuleStatus Status = ModuleStatus.Idle;

        private Renderer renderer;
        private MaterialPropertyBlock block;
        private Color baseColor;
        private bool dimmed;

        public Vector2Int Size => BodyGrid.FootprintSize(Definition, Rotated);

        public bool Contains(Vector2Int cell)
        {
            var s = Size;
            return cell.x >= Origin.x && cell.x < Origin.x + s.x &&
                   cell.y >= Origin.y && cell.y < Origin.y + s.y;
        }

        public void SetVisual(GameObject visual, Color color)
        {
            Visual = visual;
            renderer = visual.GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            baseColor = color;
            Apply(color);
        }

        /// <summary>Затемняет модуль, когда он не работает.</summary>
        public void SetDimmed(bool value)
        {
            if (value == dimmed || renderer == null) return;
            dimmed = value;
            Apply(value ? Color.Lerp(baseColor, Color.black, 0.55f) : baseColor);
        }

        private void Apply(Color color)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }
    }
}

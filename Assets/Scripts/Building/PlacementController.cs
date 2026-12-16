using UnityEngine;

namespace TruckCamper
{
    /// <summary>Размещение стройплощадки: голограмма на полу кузова (или на крыше) с сеткой, R — поворот,
    /// зелёный/красный цвет, ЛКМ — поставить, ПКМ — отмена.</summary>
    public class PlacementController : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;

        public BlueprintDefinition Active { get; private set; }
        public static int EscConsumedFrame = -1;

        private bool rotated;
        private GameObject holo;
        private Material holoMaterial;

        public void Begin(BlueprintDefinition def)
        {
            Active = def;
            rotated = false;
            WarningCenter.Instance?.Toast($"Размещение: {def.displayName}. ЛКМ — поставить, R — повернуть, ПКМ — отмена");
        }

        public void Cancel()
        {
            Active = null;
            if (holo != null) holo.SetActive(false);
        }

        private void Update()
        {
            var input = PlayerInput.Instance;
            if (Active == null || input == null) return;
            if (CursorState.UiOpen || player.Seated) { if (holo != null) holo.SetActive(false); return; }

            if (input.Fire2Pressed || input.PausePressed)
            {
                if (input.PausePressed) EscConsumedFrame = Time.frameCount;
                Cancel();
                return;
            }
            if (input.RotatePressed) rotated = !rotated;

            var grid = TruckGrid.For(Active.surface);
            if (grid == null) return;
            EnsureHolo();

            var settings = GameBootstrap.Settings;
            var cam = player.PlayerCamera;
            if (!grid.TryGetCell(new Ray(cam.transform.position, cam.transform.forward), settings.maxPlacementDistance, out var cell))
            {
                holo.SetActive(false);
                return;
            }

            var size = TruckGrid.Footprint(Active, rotated);
            var origin = cell - new Vector2Int((size.x - 1) / 2, (size.y - 1) / 2);
            bool ok = grid.Check(Active, origin, rotated) == TruckGrid.PlaceResult.Ok;

            holo.SetActive(true);
            holo.transform.SetParent(grid.Origin, false);
            holo.transform.localRotation = Quaternion.identity;
            holo.transform.localPosition = grid.FootprintLocalCenter(origin, size) + Vector3.up * 0.04f;
            holo.transform.localScale = new Vector3(size.y * grid.CellSize, 0.08f, size.x * grid.CellSize);
            holoMaterial.color = ok ? settings.holoOkColor : settings.holoBadColor;

            if (input.FirePressed)
            {
                if (ok)
                {
                    ConstructionSite.Create(Active, grid, origin, rotated);
                    WarningCenter.Instance?.Toast($"Стройплощадка «{Active.displayName}» готова. Несите детали.");
                    Cancel();
                }
                else WarningCenter.Instance?.Toast("Слишком тесно: здесь нельзя");
            }
        }

        private void EnsureHolo()
        {
            if (holo != null) return;
            holo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            holo.name = "PlacementHologram";
            Destroy(holo.GetComponent<Collider>());
            holoMaterial = new Material(GameBootstrap.Settings.holoMaterial);
            holo.GetComponent<Renderer>().sharedMaterial = holoMaterial;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TruckCamper
{
    /// <summary>Режим строительства: выбор модуля, призрак на сетке, установка/удаление/поворот.</summary>
    public class BuildModeController : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private TruckController truck;
        [SerializeField] private List<ModuleDefinition> availableModules = new List<ModuleDefinition>();

        public bool IsBuilding { get; private set; }
        public int SelectedIndex { get; private set; }
        public bool Rotated { get; private set; }
        public PlacedModule Hovered { get; private set; }
        public IReadOnlyList<ModuleDefinition> AvailableModules => availableModules;
        public ModuleDefinition Selected =>
            SelectedIndex >= 0 && SelectedIndex < availableModules.Count ? availableModules[SelectedIndex] : null;

        public event Action<bool> ModeChanged;

        private BodyGrid grid;
        private Vector2Int cursorCell;
        private bool usingMouse = true;
        private Vector2 prevNavigate;
        private GameObject ghost;
        private Material ghostMaterial;

        private void Start()
        {
            grid = BodyGrid.Instance;
            cursorCell = new Vector2Int(grid.Width / 2, grid.Height / 2);
            CreateGhost();
        }

        private void CreateGhost()
        {
            ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghost.name = "ModuleGhost";
            Destroy(ghost.GetComponent<Collider>());
            ghost.transform.SetParent(grid.Origin, false);
            ghostMaterial = new Material(settings.ghostMaterial);
            ghost.GetComponent<Renderer>().sharedMaterial = ghostMaterial;
            ghost.SetActive(false);
        }

        public void SetBuilding(bool on)
        {
            if (on == IsBuilding) return;
            if (on && truck != null && truck.SpeedMs > settings.maxBuildSpeedMs)
            {
                WarningCenter.Instance?.Toast("Остановите грузовик, чтобы строить");
                return;
            }
            IsBuilding = on;
            if (truck != null) truck.ControlsEnabled = !on;
            if (!on)
            {
                ghost.SetActive(false);
                Hovered = null;
                WarningCenter.Instance?.Set("cramped", "", false);
            }
            ModeChanged?.Invoke(on);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= availableModules.Count) return;
            SelectedIndex = index;
        }

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null || grid == null) return;

            if (input.BuildPressed) SetBuilding(!IsBuilding);
            if (!IsBuilding) return;

            HandleSelection(input);
            if (input.RotatePressed) Rotated = !Rotated;
            UpdateCursor(input);

            var def = Selected;
            Hovered = grid.GetAt(cursorCell);
            if (def == null)
            {
                ghost.SetActive(false);
                return;
            }

            var size = BodyGrid.FootprintSize(def, Rotated);
            var origin = cursorCell - new Vector2Int((size.x - 1) / 2, (size.y - 1) / 2);
            var result = grid.CheckPlacement(def, origin, Rotated);
            UpdateGhost(def, origin, size, result);

            WarningCenter.Instance?.Set("cramped", $"Слишком тесно: для «{def.displayName}» нет места", !grid.HasSpaceFor(def));

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (input.PlacePressed && !(usingMouse && overUi)) TryPlace(def, origin, result);
            if (input.RemovePressed && !(usingMouse && overUi)) TryRemove();
        }

        private void HandleSelection(GameInput input)
        {
            int count = availableModules.Count;
            if (count == 0) return;
            if (input.NextPressed) SelectedIndex = (SelectedIndex + 1) % count;
            if (input.PrevPressed) SelectedIndex = (SelectedIndex - 1 + count) % count;

            var kb = Keyboard.current;
            if (kb == null) return;
            for (int i = 0; i < count && i < 9; i++)
            {
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SelectedIndex = i;
            }
        }

        private void UpdateCursor(GameInput input)
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f) usingMouse = true;

            // Геймпад: D-pad двигает курсор по клеткам
            Vector2 nav = input.Navigate;
            if (nav.sqrMagnitude > 0.25f && prevNavigate.sqrMagnitude <= 0.25f)
            {
                usingMouse = false;
                // вправо на экране = вдоль кузова вперёд, вверх на экране = к левому борту
                cursorCell += new Vector2Int(Mathf.RoundToInt(nav.x), -Mathf.RoundToInt(nav.y));
                cursorCell.x = Mathf.Clamp(cursorCell.x, 0, grid.Width - 1);
                cursorCell.y = Mathf.Clamp(cursorCell.y, 0, grid.Height - 1);
            }
            prevNavigate = nav;

            var cam = Camera.main;
            if (usingMouse && mouse != null && cam != null)
            {
                if (grid.TryGetCell(cam.ScreenPointToRay(mouse.position.ReadValue()), out var cell))
                    cursorCell = cell;
            }
        }

        private void UpdateGhost(ModuleDefinition def, Vector2Int origin, Vector2Int size, BodyGrid.PlaceResult result)
        {
            ghost.SetActive(true);
            var t = ghost.transform;
            t.localPosition = grid.FootprintLocalCenter(origin, size) + Vector3.up * (def.height * 0.5f + 0.02f);
            t.localScale = new Vector3(size.y * grid.CellSize, def.height, size.x * grid.CellSize);
            ghostMaterial.color = result == BodyGrid.PlaceResult.Ok ? settings.ghostOkColor : settings.ghostBadColor;
        }

        private void TryPlace(ModuleDefinition def, Vector2Int origin, BodyGrid.PlaceResult result)
        {
            var warnings = WarningCenter.Instance;
            switch (result)
            {
                case BodyGrid.PlaceResult.Ok:
                    grid.TryPlace(def, origin, Rotated);
                    break;
                case BodyGrid.PlaceResult.NotEnoughMaterials:
                    warnings?.Toast($"Не хватает материалов: нужно {def.cost:0}");
                    break;
                default:
                    warnings?.Toast("Слишком тесно");
                    break;
            }
        }

        private void TryRemove()
        {
            var module = grid.GetAt(cursorCell);
            if (module == null) return;
            grid.Remove(module, true);
            WarningCenter.Instance?.Toast($"Убрано: {module.Definition.displayName} (+{module.Definition.cost:0} материалов)");
        }
    }
}

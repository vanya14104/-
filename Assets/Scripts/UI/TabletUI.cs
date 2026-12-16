using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TruckCamper
{
    /// <summary>Планшет с чертежами (Tab): список модулей, стадии и детали, кнопка «Разместить».</summary>
    public class TabletUI : MonoBehaviour
    {
        [SerializeField] private PlacementController placement;
        [SerializeField] private FirstPersonController controller;

        public static bool IsOpen { get; private set; }

        private GameObject panel;
        private Text detailText;
        private Image[] buttonImages;
        private int selected;
        private readonly StringBuilder sb = new StringBuilder();

        public void Init(RectTransform canvasRoot)
        {
            var blueprints = GameBootstrap.Catalog.blueprints;
            buttonImages = new Image[blueprints.Length];

            var bg = UiKit.Panel("Tablet", canvasRoot, new Color(0.05f, 0.07f, 0.1f, 0.96f), true);
            panel = bg.gameObject;
            UiKit.PlaceAt(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 700));

            var title = UiKit.Label("Title", bg.transform, "ПЛАНШЕТ — ЧЕРТЕЖИ", 26, TextAnchor.MiddleLeft, new Color(0.6f, 0.9f, 1f));
            UiKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(20, -10), new Vector2(-40, 40));

            for (int i = 0; i < blueprints.Length; i++)
            {
                int index = i;
                var def = blueprints[i];
                var btn = UiKit.MakeButton("Bp_" + def.name, bg.transform,
                    $"{def.displayName}  ({def.size.x}×{def.size.y}{(def.surface == PlacementSurface.Roof ? ", крыша" : "")})", 18,
                    () => selected = index);
                UiKit.Place(btn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(20, -60 - i * 48), new Vector2(330, 44));
                buttonImages[i] = btn.GetComponent<Image>();
            }

            detailText = UiKit.Label("Detail", bg.transform, "", 18, TextAnchor.UpperLeft, Color.white);
            UiKit.Place(detailText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(370, -60), new Vector2(-400, 540));

            var place = UiKit.MakeButton("PlaceButton", bg.transform, "Разместить на стройплощадке", 22, PlaceSelected);
            place.GetComponent<Image>().color = new Color(0.2f, 0.5f, 0.3f, 0.98f);
            UiKit.Place(place.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(420, 54));

            var hint = UiKit.Label("Hint", bg.transform, "Tab / Esc — закрыть", 16, TextAnchor.LowerLeft, new Color(0.7f, 0.7f, 0.7f));
            UiKit.Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(300, 30));

            panel.SetActive(false);
        }

        private void Update()
        {
            var input = PlayerInput.Instance;
            if (input == null || panel == null) return;

            if (IsOpen)
            {
                if (input.TabletPressed || input.PausePressed)
                {
                    if (input.PausePressed) PlacementController.EscConsumedFrame = Time.frameCount;
                    Close();
                    return;
                }
                Refresh();
            }
            else if (input.TabletPressed && !controller.Seated && !PauseMenu.IsOpen && !CursorState.UiOpen)
            {
                Open();
            }
        }

        private void Open()
        {
            IsOpen = true;
            panel.SetActive(true);
            CursorState.Open();
            placement.Cancel();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.SetActive(false);
            CursorState.Close();
        }

        private void PlaceSelected()
        {
            var def = GameBootstrap.Catalog.blueprints[selected];
            Close();
            placement.Begin(def);
        }

        private void Refresh()
        {
            var blueprints = GameBootstrap.Catalog.blueprints;
            for (int i = 0; i < buttonImages.Length; i++)
                buttonImages[i].color = i == selected ? new Color(0.2f, 0.45f, 0.65f, 0.98f) : new Color(0.18f, 0.2f, 0.24f, 0.95f);

            var def = blueprints[selected];
            var res = ResourceManager.Instance;
            sb.Clear();
            sb.AppendLine($"<b>{def.displayName}</b>   {def.size.x}×{def.size.y} клеток, {(def.surface == PlacementSurface.Roof ? "на крыше" : "на полу кузова")}");
            if (!string.IsNullOrEmpty(def.description)) sb.AppendLine(def.description);
            sb.AppendLine();
            for (int s = 0; s < def.stages.Length; s++)
            {
                var st = def.stages[s];
                sb.Append($"{s + 1}. {st.name}: ");
                for (int r = 0; r < st.requirements.Length; r++)
                {
                    sb.Append($"{st.requirements[r].item.displayName} ×{st.requirements[r].count}");
                    if (r < st.requirements.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(st.tool == ToolType.None ? "  (руками)" : $"  [{ConstructionSite.ToolName(st.tool)}, {st.workSeconds:0.#} с]");
            }
            sb.AppendLine();
            AppendRates("Тратит", def.consumption, res, true);
            AppendRates("Даёт", def.production, res, true);
            AppendRates("Увеличивает максимум", def.capacityBonus, res, false);
            if (def.productionScalesWithSunlight) sb.AppendLine("Работает только днём");
            if (def.requires.Length > 0)
            {
                sb.Append("Для работы нужны: ");
                for (int i = 0; i < def.requires.Length; i++) sb.Append(def.requires[i].displayName + (i < def.requires.Length - 1 ? ", " : ""));
                sb.AppendLine();
            }
            if (def.toggleable) sb.AppendLine("Включается и выключается на E");
            detailText.text = sb.ToString();
        }

        private void AppendRates(string title, ResourceAmount[] amounts, ResourceManager res, bool perSecond)
        {
            if (amounts == null || amounts.Length == 0) return;
            sb.Append(title).Append(": ");
            for (int i = 0; i < amounts.Length; i++)
            {
                var rd = res.GetDefinition(amounts[i].type);
                string name = rd != null ? rd.displayName : amounts[i].type.ToString();
                string unit = rd != null ? rd.unit : "";
                sb.Append(perSecond ? $"{amounts[i].amount:0.###} {unit}/с {name}" : $"+{amounts[i].amount:0.###} {unit} {name}");
                if (i < amounts.Length - 1) sb.Append(", ");
            }
            sb.AppendLine();
        }
    }
}

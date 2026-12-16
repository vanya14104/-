using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruckCamper
{
    /// <summary>Панель выбора модулей в режиме строительства (слева).</summary>
    public class BuildPanelUI : MonoBehaviour
    {
        [SerializeField] private BuildModeController build;

        private GameObject panel;
        private readonly List<Image> buttonImages = new List<Image>();
        private Text infoText;
        private readonly StringBuilder sb = new StringBuilder();

        private static readonly Color Normal = new Color(0.15f, 0.17f, 0.2f, 0.9f);
        private static readonly Color Selected = new Color(0.2f, 0.5f, 0.3f, 0.95f);

        public void Init(RectTransform canvasRoot)
        {
            var modules = build.AvailableModules;
            const float btnH = 46f;
            const float infoH = 190f;
            float height = 52f + modules.Count * (btnH + 4f) + infoH;

            var bg = UiKit.Panel("BuildPanel", canvasRoot, new Color(0f, 0f, 0f, 0.65f), true);
            panel = bg.gameObject;
            UiKit.Place(bg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(20, -70), new Vector2(480, height));

            var header = UiKit.Label("Header", bg.transform, "СТРОИТЕЛЬСТВО", 22, TextAnchor.MiddleCenter, new Color(0.7f, 1f, 0.7f));
            UiKit.Place(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Vector2(0, -6), new Vector2(0, 36));

            for (int i = 0; i < modules.Count; i++)
            {
                int index = i;
                var def = modules[i];
                var btnImg = UiKit.Panel("Btn_" + def.displayName, bg.transform, Normal, true);
                UiKit.Place(btnImg.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                    new Vector2(0, -46 - i * (btnH + 4f)), new Vector2(-20, btnH));
                var button = btnImg.gameObject.AddComponent<Button>();
                button.targetGraphic = btnImg;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    build.Select(index);
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                });
                buttonImages.Add(btnImg);

                // Цветной квадрат = цвет модуля в кузове
                var swatch = UiKit.Panel("Swatch", btnImg.transform, def.color);
                UiKit.Place(swatch.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(8, 0), new Vector2(26, 26));

                var label = UiKit.Label("Label", btnImg.transform,
                    $"{i + 1}. {def.displayName}   {def.size.x}×{def.size.y}   {def.cost:0} мат.",
                    18, TextAnchor.MiddleLeft, Color.white);
                UiKit.Place(label.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
                    new Vector2(20, 0), new Vector2(-50, 0));
            }

            infoText = UiKit.Label("Info", bg.transform, "", 16, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.9f));
            UiKit.Place(infoText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                new Vector2(0, 8), new Vector2(-24, infoH));

            panel.SetActive(false);
        }

        private void Update()
        {
            if (panel == null || build == null) return;
            panel.SetActive(build.IsBuilding);
            if (!build.IsBuilding) return;

            for (int i = 0; i < buttonImages.Count; i++)
                buttonImages[i].color = i == build.SelectedIndex ? Selected : Normal;

            sb.Clear();
            var def = build.Selected;
            if (def != null)
            {
                var size = BodyGrid.FootprintSize(def, build.Rotated);
                sb.AppendLine($"<b>{def.displayName}</b>  ({size.x}×{size.y}{(build.Rotated ? ", повёрнут" : "")})");
                if (!string.IsNullOrEmpty(def.description)) sb.AppendLine(def.description);
                AppendRates(def.consumption, "Тратит");
                AppendRates(def.production, def.productionScalesWithSunlight ? "Даёт днём" : "Даёт");
                AppendRates(def.capacityBonus, "Максимум", false);
                if (def.requiredModule != null) sb.AppendLine($"Нужен модуль: {def.requiredModule.displayName}");
            }
            if (build.Hovered != null)
                sb.AppendLine($"\nПод курсором: {build.Hovered.Definition.displayName} — {StatusText(build.Hovered.Status)}");
            infoText.text = sb.ToString();
        }

        private void AppendRates(ResourceAmount[] amounts, string title, bool perSecond = true)
        {
            if (amounts == null || amounts.Length == 0) return;
            var res = ResourceManager.Instance;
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

        private static string StatusText(ModuleStatus s)
        {
            switch (s)
            {
                case ModuleStatus.Working: return "работает";
                case ModuleStatus.Idle: return "готов";
                case ModuleStatus.NoPower: return "нет заряда";
                case ModuleStatus.NoWater: return "нет воды";
                case ModuleStatus.NoResource: return "нет ресурса";
                case ModuleStatus.DirtyFull: return "некуда сливать";
                case ModuleStatus.MissingRequirement: return "не хватает модуля";
                case ModuleStatus.Night: return "ночь";
                default: return "";
            }
        }
    }
}

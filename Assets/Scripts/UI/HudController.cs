using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TruckCamper
{
    /// <summary>HUD: полоски ресурсов, скорость, предупреждения, подсказки, список точек. UI строится кодом при старте.</summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private TruckController truck;
        [SerializeField] private BuildModeController build;
        [SerializeField] private BuildPanelUI buildPanel;

        private class Row
        {
            public ResourceDefinition def;
            public RectTransform fill;
            public Text value;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly List<string> warningBuffer = new List<string>();
        private readonly StringBuilder sb = new StringBuilder();

        private Text speedText, clockText, stationsText, warningsText, toastText, promptText, hintText;
        private RectTransform warningsPanel;
        private GameObject toastPanel, promptPanel;
        private bool ready;

        private const string DriveHint =
            "WASD / стрелки — ехать   Space — ручник   E — строительство   F — взаимодействие   F5 — сохранить   F9 — загрузить";
        private const string BuildHint =
            "ЛКМ — поставить   ПКМ — убрать   R — повернуть   1-9 / Tab / Q — выбор модуля   E — выйти из строительства";

        private void Start()
        {
            BuildUi();
            ready = true;
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("HudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            BuildResourcePanel(root);
            BuildSpeedPanel(root);
            BuildWarnings(root);
            BuildBottom(root);

            if (buildPanel != null) buildPanel.Init(root);
        }

        private void BuildResourcePanel(RectTransform root)
        {
            var res = ResourceManager.Instance;
            const float rowH = 34f;
            float height = 16f + res.Definitions.Count * rowH;

            var panel = UiKit.Panel("Resources", root, new Color(0f, 0f, 0f, 0.5f));
            UiKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(20, -20), new Vector2(480, height));

            for (int i = 0; i < res.Definitions.Count; i++)
            {
                var def = res.Definitions[i];
                float y = -8f - i * rowH;

                var label = UiKit.Label("Label", panel.transform, def.displayName, 18, TextAnchor.MiddleLeft, Color.white);
                UiKit.Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(12, y), new Vector2(125, rowH));

                RectTransform fill = null;
                if (def.showBar)
                {
                    var bg = UiKit.Panel("BarBg", panel.transform, new Color(1, 1, 1, 0.15f));
                    UiKit.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                        new Vector2(140, y - 8), new Vector2(150, 18));
                    var f = UiKit.Panel("Fill", bg.transform, def.color);
                    fill = f.rectTransform;
                    fill.anchorMin = Vector2.zero;
                    fill.anchorMax = new Vector2(0, 1);
                    fill.offsetMin = Vector2.zero;
                    fill.offsetMax = Vector2.zero;
                }

                var value = UiKit.Label("Value", panel.transform, "", 16, TextAnchor.MiddleLeft, Color.white);
                UiKit.Place(value.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(300, y), new Vector2(175, rowH));

                rows.Add(new Row { def = def, fill = fill, value = value });
            }
        }

        private void BuildSpeedPanel(RectTransform root)
        {
            var panel = UiKit.Panel("Speed", root, new Color(0f, 0f, 0f, 0.5f));
            UiKit.Place(panel.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-20, -20), new Vector2(330, 130));

            speedText = UiKit.Label("SpeedText", panel.transform, "0 км/ч", 44, TextAnchor.MiddleCenter, Color.white);
            UiKit.Place(speedText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Vector2(0, -8), new Vector2(0, 64));
            clockText = UiKit.Label("Clock", panel.transform, "", 20, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.7f));
            UiKit.Place(clockText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Vector2(0, -76), new Vector2(0, 30));

            var stations = UiKit.Panel("Stations", root, new Color(0f, 0f, 0f, 0.5f));
            UiKit.Place(stations.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-20, -160), new Vector2(330, 170));
            stationsText = UiKit.Label("StationsText", stations.transform, "", 17, TextAnchor.UpperLeft, Color.white);
            UiKit.Stretch(stationsText.rectTransform, 10);
        }

        private void BuildWarnings(RectTransform root)
        {
            var panel = UiKit.Panel("Warnings", root, new Color(0.25f, 0.02f, 0.02f, 0.75f));
            warningsPanel = panel.rectTransform;
            UiKit.Place(warningsPanel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -20), new Vector2(620, 60));
            warningsText = UiKit.Label("WarningsText", panel.transform, "", 22, TextAnchor.UpperLeft, new Color(1f, 0.55f, 0.4f));
            UiKit.Stretch(warningsText.rectTransform, 12);

            var toast = UiKit.Panel("Toast", root, new Color(0f, 0f, 0f, 0.7f));
            toastPanel = toast.gameObject;
            UiKit.Place(toast.rectTransform, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760, 50));
            toastText = UiKit.Label("ToastText", toast.transform, "", 26, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.4f));
            UiKit.Stretch(toastText.rectTransform);
        }

        private void BuildBottom(RectTransform root)
        {
            var prompt = UiKit.Panel("Prompt", root, new Color(0f, 0f, 0f, 0.7f));
            promptPanel = prompt.gameObject;
            UiKit.Place(prompt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0, 80), new Vector2(900, 56));
            promptText = UiKit.Label("PromptText", prompt.transform, "", 26, TextAnchor.MiddleCenter, Color.white);
            UiKit.Stretch(promptText.rectTransform);

            var hint = UiKit.Panel("Hints", root, new Color(0f, 0f, 0f, 0.5f));
            UiKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0, 20), new Vector2(1500, 40));
            hintText = UiKit.Label("HintText", hint.transform, DriveHint, 18, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
            UiKit.Stretch(hintText.rectTransform);
        }

        private void Update()
        {
            if (!ready) return;
            UpdateResources();
            UpdateSpeedAndClock();
            UpdateStations();
            UpdateWarnings();
            UpdatePrompt();
            hintText.text = build != null && build.IsBuilding ? BuildHint : DriveHint;
        }

        private void UpdateResources()
        {
            var res = ResourceManager.Instance;
            foreach (var row in rows)
            {
                float v = res.Get(row.def.type);
                float m = res.GetMax(row.def.type);
                string fmt = "F" + row.def.decimals;
                string unit = string.IsNullOrEmpty(row.def.unit) ? "" : " " + row.def.unit;
                if (row.fill != null)
                {
                    row.fill.anchorMax = new Vector2(m > 0f ? Mathf.Clamp01(v / m) : 0f, 1f);
                    row.value.text = $"{v.ToString(fmt)} / {m.ToString(fmt)}{unit}";
                }
                else
                {
                    row.value.text = v.ToString(fmt) + unit;
                }
            }
        }

        private void UpdateSpeedAndClock()
        {
            if (truck != null) speedText.text = $"{truck.SpeedKmh:0} км/ч";
            var dn = DayNightCycle.Instance;
            if (dn != null)
            {
                int h = Mathf.FloorToInt(dn.Hours);
                int m = Mathf.FloorToInt((dn.Hours - h) * 60f);
                clockText.text = $"{(dn.IsDay ? "День" : "Ночь")}  {h:00}:{m:00}";
            }
        }

        private void UpdateStations()
        {
            if (truck == null) return;
            sb.Clear();
            sb.AppendLine("Точки на карте:");
            Vector3 fwd = truck.transform.forward; fwd.y = 0f;
            foreach (var zone in StationZone.All)
            {
                Vector3 to = zone.transform.position - truck.transform.position; to.y = 0f;
                float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
                string dir = Mathf.Abs(angle) < 30f ? "впереди"
                    : Mathf.Abs(angle) > 150f ? "сзади"
                    : angle > 0f ? "справа" : "слева";
                sb.AppendLine($"{zone.Definition.displayName} — {to.magnitude:0} м, {dir}");
            }
            stationsText.text = sb.ToString();
        }

        private void UpdateWarnings()
        {
            var wc = WarningCenter.Instance;
            if (wc == null) return;

            wc.GetActive(warningBuffer);
            warningBuffer.RemoveAll(string.IsNullOrEmpty);
            warningsPanel.gameObject.SetActive(warningBuffer.Count > 0);
            if (warningBuffer.Count > 0)
            {
                sb.Clear();
                foreach (var w in warningBuffer) sb.AppendLine("• " + w);
                warningsText.text = sb.ToString().TrimEnd();
                warningsPanel.sizeDelta = new Vector2(620, 24 + warningBuffer.Count * 30);
            }

            string toast = wc.CurrentToast;
            toastPanel.SetActive(toast != null);
            if (toast != null) toastText.text = toast;
        }

        private void UpdatePrompt()
        {
            var zone = StationZone.Current;
            bool show = zone != null && !(build != null && build.IsBuilding);
            promptPanel.SetActive(show);
            if (show) promptText.text = zone.GetPrompt();
        }
    }
}

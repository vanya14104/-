using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TruckCamper
{
    /// <summary>HUD: прицел, подсказки, кольцо прогресса, пояс инструментов, ресурсы, предупреждения, скорость.
    /// Интерфейс строится кодом при старте.</summary>
    public class Hud : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private TruckCabin cabin;
        [SerializeField] private PlacementController placement;
        [SerializeField] private TabletUI tablet;
        [SerializeField] private PauseMenu pauseMenu;

        private class Row { public ResourceDefinition def; public RectTransform fill; public Text value; }

        private readonly List<Row> rows = new List<Row>();
        private readonly List<string> warnBuffer = new List<string>();
        private readonly StringBuilder sb = new StringBuilder();
        private readonly Image[] slotImages = new Image[PlayerHands.BeltSize];
        private readonly Text[] slotTexts = new Text[PlayerHands.BeltSize];

        private RectTransform root, warningsPanel;
        private Image crosshair, ring;
        private Text promptText, infoText, toolText, heldText, warningsText, toastText, speedText, clockText, hintText, seatText;
        private GameObject toastPanel, speedPanel;
        private bool ready;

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
            root = (RectTransform)canvasGo.transform;

            BuildCenter();
            BuildBelt();
            BuildResources();
            BuildTop();
            BuildCorner();

            if (tablet != null) tablet.Init(root);
            if (pauseMenu != null) pauseMenu.Init(root);
        }

        // ---------- Центр: прицел, подсказки ----------

        private void BuildCenter()
        {
            crosshair = UiKit.Panel("Crosshair", root, new Color(1f, 1f, 1f, 0.85f));
            crosshair.sprite = UiKit.Disc;
            UiKit.PlaceAt(crosshair.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));

            ring = UiKit.Panel("HoldRing", root, new Color(1f, 0.85f, 0.3f, 0.95f));
            ring.sprite = UiKit.Ring;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            UiKit.PlaceAt(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            ring.gameObject.SetActive(false);

            promptText = UiKit.Label("Prompt", root, "", 26, TextAnchor.MiddleCenter, Color.white, true);
            UiKit.PlaceAt(promptText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(1000, 36));
            infoText = UiKit.Label("Info", root, "", 19, TextAnchor.UpperCenter, new Color(0.85f, 0.9f, 1f), true);
            UiKit.PlaceAt(infoText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1000, 90));
            toolText = UiKit.Label("ToolPrompt", root, "", 22, TextAnchor.UpperCenter, new Color(1f, 0.88f, 0.4f), true);
            UiKit.PlaceAt(toolText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(1000, 70));
        }

        // ---------- Пояс инструментов и предмет в руках ----------

        private void BuildBelt()
        {
            heldText = UiKit.Label("Held", root, "", 22, TextAnchor.MiddleCenter, Color.white, true);
            UiKit.PlaceAt(heldText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 104), new Vector2(900, 30));

            for (int i = 0; i < PlayerHands.BeltSize; i++)
            {
                var slot = UiKit.Panel("Slot" + (i + 1), root, new Color(0f, 0f, 0f, 0.55f));
                UiKit.PlaceAt(slot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2((i - (PlayerHands.BeltSize - 1) / 2f) * 92f, 20), new Vector2(86, 76));
                slotImages[i] = slot;
                var t = UiKit.Label("Text", slot.transform, "", 15, TextAnchor.MiddleCenter, Color.white);
                UiKit.Stretch(t.rectTransform, 4);
                slotTexts[i] = t;
            }
        }

        // ---------- Ресурсы (слева внизу, компактно) ----------

        private void BuildResources()
        {
            var res = ResourceManager.Instance;
            const float rowH = 26f;
            var panel = UiKit.Panel("Resources", root, new Color(0f, 0f, 0f, 0.45f));
            UiKit.PlaceAt(panel.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 16), new Vector2(330, 12 + res.Definitions.Count * rowH));

            for (int i = 0; i < res.Definitions.Count; i++)
            {
                var def = res.Definitions[i];
                float y = -(8f + i * rowH);
                var label = UiKit.Label("Label", panel.transform, def.displayName, 15, TextAnchor.MiddleLeft, Color.white);
                UiKit.Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, y), new Vector2(104, rowH));

                RectTransform fill = null;
                if (def.showBar)
                {
                    var bg = UiKit.Panel("BarBg", panel.transform, new Color(1, 1, 1, 0.15f));
                    UiKit.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, y - 8), new Vector2(90, 10));
                    var f = UiKit.Panel("Fill", bg.transform, def.color);
                    fill = f.rectTransform;
                    fill.anchorMin = Vector2.zero;
                    fill.anchorMax = new Vector2(0, 1);
                    fill.offsetMin = fill.offsetMax = Vector2.zero;
                }
                var value = UiKit.Label("Value", panel.transform, "", 14, TextAnchor.MiddleLeft, Color.white);
                UiKit.Place(value.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(def.showBar ? 208 : 112, y), new Vector2(120, rowH));
                rows.Add(new Row { def = def, fill = fill, value = value });
            }
        }

        // ---------- Предупреждения и сообщения (сверху) ----------

        private void BuildTop()
        {
            var panel = UiKit.Panel("Warnings", root, new Color(0.3f, 0.03f, 0.03f, 0.7f));
            warningsPanel = panel.rectTransform;
            UiKit.PlaceAt(warningsPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(560, 50));
            warningsText = UiKit.Label("WarningsText", panel.transform, "", 20, TextAnchor.UpperLeft, new Color(1f, 0.6f, 0.45f));
            UiKit.Stretch(warningsText.rectTransform, 10);

            var toast = UiKit.Panel("Toast", root, new Color(0f, 0f, 0f, 0.7f));
            toastPanel = toast.gameObject;
            UiKit.PlaceAt(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(760, 44));
            toastText = UiKit.Label("ToastText", toast.transform, "", 22, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.5f));
            UiKit.Stretch(toastText.rectTransform);
        }

        // ---------- Угол: время, скорость, подсказки клавиш ----------

        private void BuildCorner()
        {
            var clock = UiKit.Panel("ClockPanel", root, new Color(0f, 0f, 0f, 0.45f));
            UiKit.PlaceAt(clock.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(210, 36));
            clockText = UiKit.Label("Clock", clock.transform, "", 20, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.7f));
            UiKit.Stretch(clockText.rectTransform);

            var speed = UiKit.Panel("SpeedPanel", root, new Color(0f, 0f, 0f, 0.5f));
            speedPanel = speed.gameObject;
            UiKit.PlaceAt(speed.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 16), new Vector2(230, 70));
            speedText = UiKit.Label("Speed", speed.transform, "", 36, TextAnchor.MiddleCenter, Color.white);
            UiKit.Stretch(speedText.rectTransform);

            hintText = UiKit.Label("Hints", root, "", 15, TextAnchor.LowerRight, new Color(0.85f, 0.85f, 0.85f, 0.9f), true);
            UiKit.PlaceAt(hintText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 96), new Vector2(520, 120));

            seatText = UiKit.Label("Seat", root, "", 22, TextAnchor.MiddleCenter, Color.white, true);
            UiKit.PlaceAt(seatText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(1100, 40));
        }

        // ---------- Обновление ----------

        private void Update()
        {
            if (!ready) return;
            bool seated = controller.Seated;
            bool ui = CursorState.UiOpen;

            UpdateResources();
            UpdateWarnings();
            UpdateClock();

            speedPanel.SetActive(seated);
            if (seated) speedText.text = $"{cabin.Truck.SpeedKmh:0} км/ч";

            crosshair.gameObject.SetActive(!ui && !seated);
            UpdateInteraction(seated, ui);
            UpdateBelt();
            UpdateHints(seated);
        }

        private void UpdateInteraction(bool seated, bool ui)
        {
            bool show = !ui && !seated;
            promptText.text = show ? interactor.Prompt ?? "" : "";
            infoText.text = show ? interactor.Info ?? "" : "";
            toolText.text = show ? interactor.ToolPrompt ?? "" : "";

            if (placement != null && placement.Active != null && show)
                toolText.text = $"Размещение: {placement.Active.displayName}\nЛКМ — поставить, R — повернуть, ПКМ — отмена";

            float p = interactor.Progress;
            ring.gameObject.SetActive(p >= 0f && show);
            if (p >= 0f) ring.fillAmount = p;
            crosshair.transform.localScale = interactor.Target != null ? Vector3.one * 1.8f : Vector3.one;

            seatText.text = seated ? "[F] Выйти из кабины (остановитесь)    [L] Фары    Пробел — ручник    Мышь — осмотреться" : "";
        }

        private void UpdateBelt()
        {
            for (int i = 0; i < PlayerHands.BeltSize; i++)
            {
                var def = hands.belt[i];
                bool selected = hands.Selected == i && hands.Held == null && hands.Connector == null;
                slotImages[i].color = selected ? new Color(0.9f, 0.7f, 0.2f, 0.75f) : new Color(0f, 0f, 0f, 0.55f);
                slotTexts[i].text = $"{i + 1}\n{(def != null ? def.displayName : "—")}";
            }
            if (hands.Held != null)
            {
                string count = hands.Held.Count > 1 ? $" ×{hands.Held.Count}" : "";
                heldText.text = $"В руках: {hands.Held.Def.displayName}{count}   [Q] бросить   [ПКМ] положить";
            }
            else if (hands.Connector != null) heldText.text = "В руках: шланг/пистолет   [Q] вернуть";
            else heldText.text = "";
        }

        private void UpdateHints(bool seated)
        {
            sb.Clear();
            if (!seated)
            {
                sb.AppendLine("WASD — ходьба   Shift — бег   Ctrl — присесть   Пробел — прыжок");
                sb.AppendLine("Tab — планшет (чертежи)   Колесо / 1-4 — инструменты");
                sb.AppendLine("Esc — меню   F5 / F9 — сохранить / загрузить");
            }
            else sb.AppendLine("WASD — ехать   Пробел — ручник   L — фары   Esc — меню");
            hintText.text = sb.ToString();
        }

        private void UpdateResources()
        {
            var res = ResourceManager.Instance;
            foreach (var row in rows)
            {
                float v = res.Get(row.def.type), m = res.GetMax(row.def.type);
                string fmt = "F" + row.def.decimals;
                string unit = string.IsNullOrEmpty(row.def.unit) ? "" : " " + row.def.unit;
                if (row.fill != null)
                {
                    row.fill.anchorMax = new Vector2(m > 0f ? Mathf.Clamp01(v / m) : 0f, 1f);
                    row.value.text = $"{v.ToString(fmt)}/{m.ToString(fmt)}{unit}";
                }
                else row.value.text = $"{v.ToString(fmt)} ₽";
            }
        }

        private void UpdateWarnings()
        {
            var wc = WarningCenter.Instance;
            if (wc == null) return;
            wc.GetActive(warnBuffer);
            warnBuffer.RemoveAll(string.IsNullOrEmpty);
            warningsPanel.gameObject.SetActive(warnBuffer.Count > 0);
            if (warnBuffer.Count > 0)
            {
                sb.Clear();
                foreach (var w in warnBuffer) sb.AppendLine("• " + w);
                warningsText.text = sb.ToString().TrimEnd();
                warningsPanel.sizeDelta = new Vector2(560, 20 + warnBuffer.Count * 27);
            }
            string toast = wc.CurrentToast;
            toastPanel.SetActive(toast != null);
            if (toast != null) toastText.text = toast;
        }

        private void UpdateClock()
        {
            var dn = DayNightCycle.Instance;
            if (dn == null) return;
            int h = Mathf.FloorToInt(dn.Hours);
            int m = Mathf.FloorToInt((dn.Hours - h) * 60f);
            clockText.text = $"{(dn.IsDay ? "День" : "Ночь")}  {h:00}:{m:00}";
        }
    }
}

using UnityEngine;

namespace TruckCamper
{
    /// <summary>Меню паузы (Esc): продолжить, сохранить, загрузить, выход.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private GameObject panel;

        public void Init(RectTransform canvasRoot)
        {
            var dim = UiKit.Panel("PauseDim", canvasRoot, new Color(0f, 0f, 0f, 0.6f), true);
            panel = dim.gameObject;
            UiKit.Stretch(dim.rectTransform);

            var title = UiKit.Label("Title", dim.transform, "ПАУЗА", 44, TextAnchor.MiddleCenter, Color.white);
            UiKit.PlaceAt(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(400, 60));

            string[] names = { "Продолжить", "Сохранить (F5)", "Загрузить (F9)", "Выход" };
            UnityEngine.Events.UnityAction[] actions = { Close, () => SaveSystem.Instance?.Save(), () => { SaveSystem.Instance?.Load(); Close(); }, Quit };
            for (int i = 0; i < names.Length; i++)
            {
                var b = UiKit.MakeButton("Btn" + i, dim.transform, names[i], 26, actions[i]);
                b.GetComponentInChildren<UnityEngine.UI.Text>().alignment = TextAnchor.MiddleCenter;
                UiKit.PlaceAt(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60 - i * 70), new Vector2(380, 56));
            }
            panel.SetActive(false);
        }

        // Esc обрабатываем после планшета и размещения (они «съедают» Esc в Update)
        private void LateUpdate()
        {
            var input = PlayerInput.Instance;
            if (input == null || panel == null) return;
            if (!input.PausePressed) return;
            if (PlacementController.EscConsumedFrame == Time.frameCount) return;
            if (IsOpen) Close(); else Open();
        }

        private void Open()
        {
            if (CursorState.UiOpen) return;
            IsOpen = true;
            panel.SetActive(true);
            CursorState.Open();
            Time.timeScale = 0f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.SetActive(false);
            CursorState.Close();
            Time.timeScale = 1f;
        }

        private void Quit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

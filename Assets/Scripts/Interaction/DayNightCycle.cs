using UnityEngine;

namespace TruckCamper
{
    /// <summary>Смена дня и ночи: вращает солнце, меняет освещение. Нужна для солнечной панели.</summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [SerializeField] private GameSettings settings;
        [SerializeField] private Light sun;

        /// <summary>0 — рассвет, 0.25 — полдень, 0.5 — закат, 0.75 — полночь.</summary>
        public float TimeOfDay { get; set; }
        /// <summary>0..1 — высота солнца над горизонтом.</summary>
        public float Sunlight { get; private set; }
        public bool IsDay => Sunlight > 0.05f;
        /// <summary>Часы 0..24 (рассвет в 6:00).</summary>
        public float Hours => (TimeOfDay * 24f + 6f) % 24f;

        private Camera cam;

        private void Awake()
        {
            Instance = this;
            TimeOfDay = settings.startTimeOfDay;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            Apply();
        }

        private void Start()
        {
            cam = Camera.main;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            TimeOfDay = (TimeOfDay + Time.deltaTime / settings.dayLengthSeconds) % 1f;
            Apply();
        }

        private void Apply()
        {
            Sunlight = Mathf.Clamp01(Mathf.Sin(TimeOfDay * Mathf.PI * 2f));
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(TimeOfDay * 360f, 30f, 0f);
                sun.intensity = Mathf.Lerp(0.03f, 1.2f, Sunlight);
            }
            RenderSettings.ambientLight = Color.Lerp(settings.nightAmbient, settings.dayAmbient, Sunlight);
            if (cam != null) cam.backgroundColor = Color.Lerp(settings.nightSky, settings.daySky, Sunlight);
        }
    }
}

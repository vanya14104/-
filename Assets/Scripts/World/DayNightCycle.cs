using UnityEngine;

namespace TruckCamper
{
    /// <summary>Смена дня и ночи: вращает солнце, меняет свет, цвет неба и туман. Нужна солнечной панели.</summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [SerializeField] private Light sun;

        /// <summary>0 — рассвет, 0.25 — полдень, 0.5 — закат, 0.75 — полночь.</summary>
        public float TimeOfDay { get; set; }
        public float Sunlight { get; private set; }
        public bool IsDay => Sunlight > 0.05f;
        public float Hours => (TimeOfDay * 24f + 6f) % 24f;

        private Camera cam;
        private GameSettings S => GameBootstrap.Settings;

        private void Awake()
        {
            Instance = this;
            TimeOfDay = S.startTimeOfDay;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = S.fogDensity;
            Apply();
        }

        private void Start() => cam = Camera.main;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            TimeOfDay = (TimeOfDay + Time.deltaTime / S.dayLengthSeconds) % 1f;
            Apply();
        }

        private void Apply()
        {
            Sunlight = Mathf.Clamp01(Mathf.Sin(TimeOfDay * Mathf.PI * 2f) * 1.6f);
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(TimeOfDay * 360f, 30f, 0f);
                sun.intensity = Mathf.Lerp(0f, 1.25f, Sunlight);
            }
            RenderSettings.ambientLight = Color.Lerp(S.nightAmbient, S.dayAmbient, Sunlight);
            RenderSettings.fogColor = Color.Lerp(S.nightFog, S.dayFog, Sunlight);
            if (cam == null) cam = Camera.main;
            if (cam != null) cam.backgroundColor = Color.Lerp(S.nightSky, S.daySky, Sunlight);
        }
    }
}

using UnityEngine;

namespace TruckCamper
{
    /// <summary>Звуки-заглушки, сгенерированные кодом (чтобы игра не была немой без внешних файлов).
    /// Настоящие клипы можно подставить в слоты AudioSource компонентов.</summary>
    public static class ProceduralAudio
    {
        private const int Rate = 44100;
        private static AudioClip step, thud, toolLoop, engine, click;

        public static AudioClip Step => step != null ? step : (step = Burst("step", 0.12f, 0.25f, 28f));
        public static AudioClip Thud => thud != null ? thud : (thud = Burst("thud", 0.25f, 0.12f, 14f));
        public static AudioClip Click => click != null ? click : (click = Burst("click", 0.06f, 0.7f, 60f));

        public static AudioClip ToolLoop
        {
            get
            {
                if (toolLoop != null) return toolLoop;
                int n = Rate / 2;
                var data = new float[n];
                var rnd = new System.Random(3);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float saw = Mathf.Repeat(t * 180f, 1f) * 2f - 1f;
                    float noise = (float)(rnd.NextDouble() * 2 - 1);
                    data[i] = (saw * 0.35f + noise * 0.25f) * 0.6f;
                }
                toolLoop = Make("toolLoop", data);
                return toolLoop;
            }
        }

        /// <summary>Двигатель: 1 секунда, целое число периодов — зацикливается без щелчка.</summary>
        public static AudioClip Engine
        {
            get
            {
                if (engine != null) return engine;
                var data = new float[Rate];
                for (int i = 0; i < Rate; i++)
                {
                    float t = i / (float)Rate;
                    float v = 0f;
                    for (int k = 1; k <= 6; k++) v += Mathf.Sin(2f * Mathf.PI * 40f * k * t) / k;
                    v += 0.4f * Mathf.Sin(2f * Mathf.PI * 20f * t);
                    data[i] = Mathf.Clamp(v * 0.35f, -1f, 1f);
                }
                engine = Make("engine", data);
                return engine;
            }
        }

        private static AudioClip Burst(string name, float seconds, float smooth, float decay)
        {
            int n = Mathf.RoundToInt(Rate * seconds);
            var data = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                y += smooth * (noise - y);
                data[i] = y * Mathf.Exp(-t * decay) * 1.5f;
            }
            return Make(name, data);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

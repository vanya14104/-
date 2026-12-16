using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Постоянные предупреждения (по ключу) и короткие сообщения (toast).</summary>
    public class WarningCenter : MonoBehaviour
    {
        public static WarningCenter Instance { get; private set; }

        private readonly List<string> keys = new List<string>();
        private readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        private string toastText;
        private float toastUntil;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Set(string key, string text, bool active)
        {
            if (active)
            {
                if (!texts.ContainsKey(key)) keys.Add(key);
                texts[key] = text;
            }
            else if (texts.Remove(key))
            {
                keys.Remove(key);
            }
        }

        public void GetActive(List<string> buffer)
        {
            buffer.Clear();
            foreach (var k in keys) buffer.Add(texts[k]);
        }

        public void Toast(string text)
        {
            toastText = text;
            float s = GameBootstrap.Settings != null ? GameBootstrap.Settings.toastSeconds : 2.5f;
            toastUntil = Time.unscaledTime + s;
        }

        public string CurrentToast => Time.unscaledTime < toastUntil ? toastText : null;
    }
}

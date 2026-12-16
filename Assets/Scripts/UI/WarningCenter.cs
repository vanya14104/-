using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Единое место для предупреждений (постоянные) и коротких сообщений (toast).</summary>
    public class WarningCenter : MonoBehaviour
    {
        public static WarningCenter Instance { get; private set; }

        [SerializeField] private GameSettings settings;

        private readonly List<string> keys = new List<string>();
        private readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        private string toastText;
        private float toastUntil;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Включает/выключает постоянное предупреждение по ключу.</summary>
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

        /// <summary>Короткое сообщение на пару секунд.</summary>
        public void Toast(string text)
        {
            toastText = text;
            toastUntil = Time.unscaledTime + (settings != null ? settings.toastSeconds : 2.5f);
        }

        public string CurrentToast => Time.unscaledTime < toastUntil ? toastText : null;
    }
}

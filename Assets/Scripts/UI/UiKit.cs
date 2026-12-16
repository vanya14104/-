using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruckCamper
{
    /// <summary>Помощники для создания uGUI из кода.</summary>
    public static class UiKit
    {
        private static Font font;
        private static Sprite disc, ring;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
                return font;
            }
        }

        /// <summary>Белый круг (для точки прицела).</summary>
        public static Sprite Disc => disc != null ? disc : (disc = MakeCircle(64, 0f));
        /// <summary>Белое кольцо (для прогресса работы, заливается по радиусу).</summary>
        public static Sprite Ring => ring != null ? ring : (ring = MakeCircle(128, 0.78f));

        private static Sprite MakeCircle(int size, float innerRatio)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = d <= 1f && d >= innerRatio ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Якорь в одной точке экрана (0..1), pivot, смещение и размер в пикселях.</summary>
        public static void PlaceAt(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size) =>
            Place(rt, anchor, anchor, pivot, pos, size);

        public static void Stretch(RectTransform rt, float margin = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        public static Image Panel(string name, Transform parent, Color color, bool raycast = false)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, TextAnchor anchor, Color color, bool shadow = false)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.85f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        public static Button MakeButton(string name, Transform parent, string text, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var img = Panel(name, parent, new Color(0.18f, 0.2f, 0.24f, 0.95f), true);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            });
            if (onClick != null) button.onClick.AddListener(onClick);
            var label = Label("Label", img.transform, text, fontSize, TextAnchor.MiddleLeft, Color.white);
            Stretch(label.rectTransform, 10);
            return button;
        }
    }
}

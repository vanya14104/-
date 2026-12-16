using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TruckCamper.EditorTools
{
    /// <summary>Общие помощники билдера сцены: примитивы, материалы-палитра, запись ссылок в сериализованные поля.</summary>
    public static class BuilderUtil
    {
        public const string MaterialsDir = "Assets/Materials";
        public const string PaletteDir = "Assets/Materials/Palette";

        private static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();

        public static void ResetCache() => palette.Clear();

        public static Shader LitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            return s != null ? s : Shader.Find("Standard");
        }

        /// <summary>Материал нужного цвета (сохраняется как ассет, чтобы пережить перезагрузку сцены).</summary>
        public static Material Mat(Color color, bool emissive = false, float smoothness = 0.15f)
        {
            string key = ColorUtility.ToHtmlStringRGB(color) + (emissive ? "E" : "") + smoothness.ToString("0.00");
            if (palette.TryGetValue(key, out var cached) && cached != null) return cached;

            string path = $"{PaletteDir}/C_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(LitShader());
                m.SetColor("_BaseColor", color);
                m.SetColor("_Color", color);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                if (emissive)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", color * 1.5f);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                AssetDatabase.CreateAsset(m, path);
            }
            palette[key] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
            Color color, bool collider = false, Vector3 euler = default, bool emissive = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat(color, emissive);
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, bool collider = false, Vector3 euler = default, bool emissive = false) =>
            Prim(PrimitiveType.Cube, name, parent, pos, scale, color, collider, euler, emissive);

        public static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, bool collider = false, Vector3 euler = default) =>
            Prim(PrimitiveType.Cylinder, name, parent, pos, scale, color, collider, euler);

        public static Transform Empty(string name, Transform parent, Vector3 pos, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go.transform;
        }

        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefs<T>(Object target, string field, IList<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}"); return; }
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}"); return; }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}"); return; }
            prop.enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[TruckCamper] Нет поля '{field}' у {target.GetType().Name}"); return; }
            prop.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

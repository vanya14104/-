using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Кэш материалов: на каждый цвет — копия URP Lit-шаблона из настроек.</summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<int, Material> cache = new Dictionary<int, Material>();
        private static Material particle;

        public static Material Get(Color color, bool emissive = false)
        {
            var template = GameBootstrap.Settings != null ? GameBootstrap.Settings.litMaterial : null;
            int key = ((Color32)color).GetHashCode() * 31 + (emissive ? 1 : 0);
            if (cache.TryGetValue(key, out var m) && m != null) return m;

            m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 1.5f);
            }
            cache[key] = m;
            return m;
        }

        /// <summary>Материал для частиц (неосвещённый).</summary>
        public static Material Particle()
        {
            if (particle != null) return particle;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            particle = new Material(shader);
            particle.SetColor("_BaseColor", Color.white);
            return particle;
        }
    }
}

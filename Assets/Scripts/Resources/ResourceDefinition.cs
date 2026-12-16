using UnityEngine;

namespace TruckCamper
{
    /// <summary>Описание ресурса: название, единица, базовый максимум, стартовое значение.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Resource", fileName = "Resource")]
    public class ResourceDefinition : ScriptableObject
    {
        public ResourceType type;
        public string displayName = "Ресурс";
        public string unit = "";
        [Tooltip("Максимум без модулей. Модули добавляют к нему свою ёмкость.")]
        public float baseMax = 0f;
        public float startValue = 0f;
        public Color color = Color.white;
        [Tooltip("Знаков после запятой в UI")]
        public int decimals = 0;
        [Tooltip("Рисовать ли полоску в HUD")]
        public bool showBar = true;
    }
}

using UnityEngine;

namespace TruckCamper
{
    public enum StationKind
    {
        Refill,     // пополнение ресурса за материалы (удерживать F)
        Drain,      // обнуляет ресурс (грязная вода)
        Scavenge    // даёт случайное число материалов, есть перезарядка
    }

    /// <summary>Описание точки на карте. Цены, скорости и награды — здесь.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Station", fileName = "Station")]
    public class StationDefinition : ScriptableObject
    {
        public string displayName = "Точка";
        public StationKind kind;
        public ResourceType resource;
        public Color color = Color.white;

        [Header("Refill")]
        [Tooltip("Единиц ресурса в секунду при удержании F")]
        public float ratePerSecond = 5f;
        [Tooltip("Материалов за единицу ресурса")]
        public float pricePerUnit = 0.5f;

        [Header("Scavenge")]
        public int minReward = 20;
        public int maxReward = 60;
        public float cooldownSeconds = 60f;
    }
}

using UnityEngine;

namespace TruckCamper
{
    public enum StationKind { Refill, Drain }

    /// <summary>Описание заправочной станции: что подаёт, скорость, цена за единицу (в рублях).</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Station", fileName = "Station")]
    public class StationDefinition : ScriptableObject
    {
        public string displayName = "Станция";
        [Tooltip("Название того, что берёшь в руки: пистолет, шнур, шланг")]
        public string connectorName = "шланг";
        public StationKind kind;
        public ResourceType resource;
        public Color color = Color.white;
        public Color hoseColor = Color.black;
        [Tooltip("Единиц ресурса в секунду, пока держишь E")]
        public float ratePerSecond = 5f;
        [Tooltip("Рублей за единицу ресурса (для слива — 0)")]
        public float pricePerUnit = 1f;
    }
}

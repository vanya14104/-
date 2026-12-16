using System;

namespace TruckCamper
{
    /// <summary>Пара «ресурс — количество» (для потребления, производства, ёмкости).</summary>
    [Serializable]
    public struct ResourceAmount
    {
        public ResourceType type;
        public float amount;

        public ResourceAmount(ResourceType type, float amount)
        {
            this.type = type;
            this.amount = amount;
        }
    }
}

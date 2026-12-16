using UnityEngine;

namespace TruckCamper
{
    /// <summary>Параметры грузовика: мотор, тормоза, руль, расход топлива, подвеска.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Truck Settings", fileName = "TruckSettings")]
    public class TruckSettings : ScriptableObject
    {
        [Header("Масса")]
        public float mass = 1800f;
        public float centerOfMassY = 0.1f;

        [Header("Мотор и тормоза")]
        public float motorTorque = 2600f;          // суммарно на все колёса
        public float reverseTorqueFactor = 0.6f;
        public float maxSpeedKmh = 85f;
        public float maxReverseSpeedKmh = 25f;
        public float brakeTorque = 3500f;          // на колесо
        public float handbrakeTorque = 7000f;      // на заднее колесо
        public float engineBrakeTorque = 150f;
        public float noFuelBrakeTorque = 700f;     // без бензина грузовик останавливается

        [Header("Руль")]
        public float maxSteerAngle = 32f;
        public float minSteerAngleAtTopSpeed = 7f;
        public float steerSpeed = 90f;             // град/сек

        [Header("Топливо (л/с)")]
        public float idleFuelPerSecond = 0.02f;
        public float fullThrottleFuelPerSecond = 0.8f;
        [Range(0f, 1f)] public float lowFuelFraction = 0.15f;

        [Header("Подвеска и сцепление")]
        public float suspensionDistance = 0.3f;
        public float suspensionSpring = 40000f;
        public float suspensionDamper = 5000f;
        public float forwardStiffness = 1.6f;
        public float sidewaysStiffness = 2.0f;
    }
}

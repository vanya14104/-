using UnityEngine;

namespace TruckCamper
{
    /// <summary>Параметры грузовика: мотор, тормоза, руль, расход топлива, подвеска, свет.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Truck Settings", fileName = "TruckSettings")]
    public class TruckSettings : ScriptableObject
    {
        [Header("Масса")]
        public float mass = 2400f;
        public float centerOfMassY = -0.15f;

        [Header("Мотор и тормоза")]
        public float motorTorque = 3000f;          // суммарно на все колёса
        public float reverseTorqueFactor = 0.6f;
        public float maxSpeedKmh = 80f;
        public float maxReverseSpeedKmh = 22f;
        public float brakeTorque = 3800f;          // на колесо
        public float handbrakeTorque = 8000f;      // на заднее колесо
        public float engineBrakeTorque = 180f;
        public float noFuelBrakeTorque = 700f;
        public float parkedBrakeTorque = 6000f;    // когда в кабине никого нет
        [Tooltip("Скорость нарастания/спада газа (1/с) — плавность педали")]
        public float throttleRise = 2.2f;
        public float throttleFall = 4f;

        [Header("Руль")]
        public float maxSteerAngle = 30f;
        public float minSteerAngleAtTopSpeed = 6f;
        public float steerSpeed = 55f;             // град/с при повороте руля
        public float steerReturnSpeed = 90f;       // град/с при возврате
        public float steeringWheelDegrees = 270f;  // поворот визуала руля при максимуме

        [Header("Топливо (л/с)")]
        public float idleFuelPerSecond = 0.02f;
        public float fullThrottleFuelPerSecond = 0.7f;
        [Range(0f, 1f)] public float lowFuelFraction = 0.15f;

        [Header("Подвеска и крены")]
        public float suspensionDistance = 0.28f;
        public float suspensionSpring = 38000f;
        public float suspensionDamper = 5200f;
        public float antiRoll = 9000f;
        public float forwardStiffness = 1.6f;
        public float sidewaysStiffness = 1.9f;

        [Header("Кабина")]
        [Tooltip("Максимальная скорость, при которой можно выйти из кабины, м/с")]
        public float exitSpeedMs = 1.5f;

        [Header("Свет (кВт·ч/с)")]
        public float headlightChargePerSecond = 0.006f;
        public float interiorLightChargePerSecond = 0.002f;
    }
}

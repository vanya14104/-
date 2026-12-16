using UnityEngine;

namespace TruckCamper
{
    /// <summary>Управление грузовиком: Rigidbody + 4 WheelCollider, расход топлива.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TruckController : MonoBehaviour
    {
        [SerializeField] private TruckSettings settings;
        [Tooltip("Порядок: передний левый, передний правый, задний левый, задний правый")]
        [SerializeField] private WheelCollider[] wheels = new WheelCollider[4];
        [SerializeField] private Transform[] wheelVisuals = new Transform[4];

        /// <summary>false в режиме строительства: грузовик стоит на ручнике.</summary>
        public bool ControlsEnabled { get; set; } = true;
        public Rigidbody Body { get; private set; }
        public float SpeedMs { get; private set; }
        public float SpeedKmh => SpeedMs * 3.6f;

        private float steerCurrent;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = settings.mass;
            Body.centerOfMass = new Vector3(0f, settings.centerOfMassY, 0f);
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.sleepThreshold = 0f;
            ConfigureWheels();
        }

        private void ConfigureWheels()
        {
            foreach (var w in wheels)
            {
                if (w == null) continue;
                w.suspensionDistance = settings.suspensionDistance;
                var spring = w.suspensionSpring;
                spring.spring = settings.suspensionSpring;
                spring.damper = settings.suspensionDamper;
                spring.targetPosition = 0.5f;
                w.suspensionSpring = spring;

                var fwd = w.forwardFriction;
                fwd.stiffness = settings.forwardStiffness;
                w.forwardFriction = fwd;

                var side = w.sidewaysFriction;
                side.stiffness = settings.sidewaysStiffness;
                w.sidewaysFriction = side;
            }
        }

        private void FixedUpdate()
        {
            Drive(Time.fixedDeltaTime);
        }

        private void Drive(float dt)
        {
            var input = GameInput.Instance;
            var res = ResourceManager.Instance;
            var warnings = WarningCenter.Instance;

            float gas = 0f, brake = 0f, steerInput = 0f;
            bool handbrake = true;
            if (ControlsEnabled && input != null)
            {
                gas = input.Gas;
                brake = input.Brake;
                steerInput = input.Steer;
                handbrake = input.Handbrake;
            }

            Vector3 velocity = Body.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            SpeedMs = velocity.magnitude;

            float fuel = res != null ? res.Get(ResourceType.Fuel) : 1f;
            bool hasFuel = fuel > 0.0001f;

            float maxForward = settings.maxSpeedKmh / 3.6f;
            float maxReverse = settings.maxReverseSpeedKmh / 3.6f;
            float motor = 0f, brakeTorque = 0f, throttle = 0f;

            if (hasFuel)
            {
                if (gas > 0.01f)
                {
                    if (forwardSpeed < maxForward) motor = gas * settings.motorTorque;
                    throttle = gas;
                }
                if (brake > 0.01f)
                {
                    if (forwardSpeed > 0.5f)
                    {
                        brakeTorque = brake * settings.brakeTorque;
                    }
                    else
                    {
                        // Почти стоим — тормоз превращается в задний ход
                        if (-forwardSpeed < maxReverse)
                            motor = -brake * settings.motorTorque * settings.reverseTorqueFactor;
                        throttle = Mathf.Max(throttle, brake * 0.5f);
                    }
                }
                if (gas <= 0.01f && brake <= 0.01f) brakeTorque = settings.engineBrakeTorque;
            }
            else
            {
                // Без топлива мотор не работает, грузовик тормозит и стоит
                brakeTorque = settings.noFuelBrakeTorque;
            }

            float handTorque = handbrake ? settings.handbrakeTorque : 0f;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                wheels[i].motorTorque = motor / wheels.Length;
                wheels[i].brakeTorque = brakeTorque + (i >= 2 ? handTorque : 0f);
            }

            // Руль: на скорости поворот уменьшается
            float steerMax = Mathf.Lerp(settings.maxSteerAngle, settings.minSteerAngleAtTopSpeed,
                Mathf.Clamp01(SpeedMs / maxForward));
            steerCurrent = Mathf.MoveTowards(steerCurrent, steerInput * steerMax, settings.steerSpeed * dt);
            if (wheels[0] != null) wheels[0].steerAngle = steerCurrent;
            if (wheels[1] != null) wheels[1].steerAngle = steerCurrent;

            // Расход топлива зависит от газа
            if (res != null && hasFuel && (throttle > 0.01f || SpeedMs > 0.5f))
            {
                float rate = settings.idleFuelPerSecond + throttle * settings.fullThrottleFuelPerSecond;
                res.Add(ResourceType.Fuel, -rate * dt);
            }

            if (res != null && warnings != null)
            {
                float max = res.GetMax(ResourceType.Fuel);
                warnings.Set("nofuel", "Нет топлива — грузовик стоит", !hasFuel);
                warnings.Set("lowfuel", "Мало топлива", hasFuel && max > 0f && fuel / max < settings.lowFuelFraction);
            }
        }

        private void Update()
        {
            // Визуал колёс следует за WheelCollider
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheelVisuals[i] == null) continue;
                wheels[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheelVisuals[i].SetPositionAndRotation(pos, rot);
            }
        }
    }
}

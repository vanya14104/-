using UnityEngine;

namespace TruckCamper
{
    /// <summary>Физика грузовика: Rigidbody + 4 WheelCollider, плавные педали и руль, антикрен, расход топлива.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TruckController : MonoBehaviour
    {
        [SerializeField] private TruckSettings settings;
        [Tooltip("Порядок: передний левый, передний правый, задний левый, задний правый")]
        [SerializeField] private WheelCollider[] wheels = new WheelCollider[4];
        [SerializeField] private Transform[] wheelVisuals = new Transform[4];
        [Tooltip("Локальные границы, внутри которых игрок едет вместе с кузовом")]
        [SerializeField] private Vector3 carryMin = new Vector3(-1.05f, 0.05f, -3.55f);
        [SerializeField] private Vector3 carryMax = new Vector3(1.05f, 4.8f, 1.35f);

        /// <summary>true, когда игрок сидит за рулём.</summary>
        public bool ControlsEnabled { get; set; }
        public Rigidbody Body { get; private set; }
        public TruckSettings Settings => settings;
        public float SpeedMs { get; private set; }
        public float SpeedKmh => SpeedMs * 3.6f;
        public bool EngineRunning { get; private set; }
        public float Rpm01 { get; private set; }
        public float Throttle01 { get; private set; }
        public float SteerNormalized { get; private set; }

        private float steerCurrent, gasSmooth;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = settings.mass;
            Body.centerOfMass = new Vector3(0f, settings.centerOfMassY, 0f);
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.sleepThreshold = 0f;
            ConfigureWheels();
        }

        public bool IsInCarryBounds(Vector3 worldPoint)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint);
            return p.x >= carryMin.x && p.x <= carryMax.x &&
                   p.y >= carryMin.y && p.y <= carryMax.y &&
                   p.z >= carryMin.z && p.z <= carryMax.z;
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

        private void FixedUpdate() => Drive(Time.fixedDeltaTime);

        private void Drive(float dt)
        {
            var input = PlayerInput.Instance;
            var res = ResourceManager.Instance;
            var warnings = WarningCenter.Instance;

            float gas = 0f, brake = 0f, steerInput = 0f;
            bool handbrake = false;
            if (ControlsEnabled && input != null && !CursorState.UiOpen)
            {
                gas = input.Gas;
                brake = input.Brake;
                steerInput = input.Steer;
                handbrake = input.HandbrakeHeld;
            }

            Vector3 velocity = Body.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            SpeedMs = velocity.magnitude;

            float fuel = res != null ? res.Get(ResourceType.Fuel) : 1f;
            bool hasFuel = fuel > 0.0001f;
            EngineRunning = ControlsEnabled && hasFuel;

            // Педаль газа нарастает и спадает плавно
            float rate = gas > gasSmooth ? settings.throttleRise : settings.throttleFall;
            gasSmooth = Mathf.MoveTowards(gasSmooth, gas, rate * dt);

            float maxForward = settings.maxSpeedKmh / 3.6f;
            float maxReverse = settings.maxReverseSpeedKmh / 3.6f;
            float motor = 0f, brakeTorque = 0f, throttle = 0f;

            if (!ControlsEnabled)
            {
                brakeTorque = settings.parkedBrakeTorque; // грузовик без водителя стоит
            }
            else if (hasFuel)
            {
                if (gasSmooth > 0.01f)
                {
                    if (forwardSpeed < maxForward) motor = gasSmooth * settings.motorTorque;
                    throttle = gasSmooth;
                }
                if (brake > 0.01f)
                {
                    if (forwardSpeed > 0.5f) brakeTorque = brake * settings.brakeTorque;
                    else
                    {
                        if (-forwardSpeed < maxReverse) motor = -brake * settings.motorTorque * settings.reverseTorqueFactor;
                        throttle = Mathf.Max(throttle, brake * 0.5f);
                    }
                }
                if (gas <= 0.01f && brake <= 0.01f) brakeTorque = settings.engineBrakeTorque;
            }
            else
            {
                brakeTorque = settings.noFuelBrakeTorque; // без топлива стоим
            }

            float handTorque = handbrake ? settings.handbrakeTorque : 0f;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                wheels[i].motorTorque = motor / wheels.Length;
                wheels[i].brakeTorque = brakeTorque + (i >= 2 ? handTorque : 0f);
            }

            // Руль: на скорости угол уменьшается, поворот и возврат плавные
            float steerMax = Mathf.Lerp(settings.maxSteerAngle, settings.minSteerAngleAtTopSpeed, Mathf.Clamp01(SpeedMs / maxForward));
            float target = steerInput * steerMax;
            float steerRate = Mathf.Abs(target) > Mathf.Abs(steerCurrent) ? settings.steerSpeed : settings.steerReturnSpeed;
            steerCurrent = Mathf.MoveTowards(steerCurrent, target, steerRate * dt);
            SteerNormalized = Mathf.Clamp(steerCurrent / settings.maxSteerAngle, -1f, 1f);
            if (wheels[0] != null) wheels[0].steerAngle = steerCurrent;
            if (wheels[1] != null) wheels[1].steerAngle = steerCurrent;

            ApplyAntiRoll(wheels[0], wheels[1]);
            ApplyAntiRoll(wheels[2], wheels[3]);

            Throttle01 = throttle;
            Rpm01 = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxForward * 0.85f + throttle * 0.35f);

            // Расход топлива зависит от газа (только при работающем двигателе)
            if (res != null && EngineRunning)
                res.Add(ResourceType.Fuel, -(settings.idleFuelPerSecond + throttle * settings.fullThrottleFuelPerSecond) * dt);

            if (res != null && warnings != null)
            {
                float max = res.GetMax(ResourceType.Fuel);
                warnings.Set("nofuel", "Нет топлива — грузовик стоит", !hasFuel);
                warnings.Set("lowfuel", "Мало топлива", hasFuel && max > 0f && fuel / max < settings.lowFuelFraction);
            }
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
        {
            if (left == null || right == null) return;
            float travelL = 1f, travelR = 1f;
            bool groundedL = left.GetGroundHit(out var hitL);
            bool groundedR = right.GetGroundHit(out var hitR);
            if (groundedL) travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            if (groundedR) travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;
            float force = (travelL - travelR) * settings.antiRoll;
            if (groundedL) Body.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (groundedR) Body.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        private void Update()
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheelVisuals[i] == null) continue;
                wheels[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheelVisuals[i].SetPositionAndRotation(pos, rot);
            }
        }

        /// <summary>Телепорт при загрузке сохранения.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}

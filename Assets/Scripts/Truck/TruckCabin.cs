using UnityEngine;

namespace TruckCamper
{
    /// <summary>Кабина: место водителя, руль, стрелки приборов (скорость, топливо, заряд), посадка и выход.</summary>
    public class TruckCabin : MonoBehaviour
    {
        [SerializeField] private TruckController truck;
        [SerializeField] private Transform seat;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform steeringWheel;
        [SerializeField] private Transform speedNeedle;
        [SerializeField] private Transform fuelNeedle;
        [SerializeField] private Transform chargeNeedle;

        public bool Occupied { get; private set; }
        public TruckController Truck => truck;

        private FirstPersonController driver;
        private PlayerHands hands;
        private Quaternion wheelBase;

        private void Start() => wheelBase = steeringWheel != null ? steeringWheel.localRotation : Quaternion.identity;

        public void Enter(PlayerInteractor player) => Enter(player.Controller, player.Hands);

        public void Enter(FirstPersonController controller, PlayerHands playerHands)
        {
            if (Occupied) return;
            driver = controller;
            hands = playerHands;
            hands.Connector?.ReleaseConnector();
            hands.SetVisible(false);
            driver.EnterSeat(seat);
            Occupied = true;
            truck.ControlsEnabled = true;
        }

        public void Exit()
        {
            if (!Occupied || driver == null) return;
            Vector3 probe = exitPoint.position + Vector3.up * 3f;
            Vector3 pos = exitPoint.position;
            if (Physics.Raycast(probe, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point + Vector3.up * 0.05f;
            driver.ExitSeat(pos, truck.transform.eulerAngles.y - 90f);
            hands.SetVisible(true);
            Occupied = false;
            truck.ControlsEnabled = false;
        }

        private void Update()
        {
            UpdateGauges();
            if (!Occupied) return;

            var input = PlayerInput.Instance;
            if (input != null && input.InteractFPressed && !CursorState.UiOpen)
            {
                if (truck.SpeedMs <= truck.Settings.exitSpeedMs) Exit();
                else WarningCenter.Instance?.Toast("Остановитесь, чтобы выйти");
            }
        }

        private void UpdateGauges()
        {
            var res = ResourceManager.Instance;
            if (steeringWheel != null)
                steeringWheel.localRotation = wheelBase * Quaternion.AngleAxis(-truck.SteerNormalized * truck.Settings.steeringWheelDegrees, Vector3.forward);
            if (res == null) return;
            SetNeedle(speedNeedle, truck.SpeedKmh / (truck.Settings.maxSpeedKmh * 1.1f));
            SetNeedle(fuelNeedle, Fraction(res, ResourceType.Fuel));
            SetNeedle(chargeNeedle, Fraction(res, ResourceType.Charge));
        }

        private static float Fraction(ResourceManager res, ResourceType t) =>
            res.GetMax(t) > 0f ? res.Get(t) / res.GetMax(t) : 0f;

        private static void SetNeedle(Transform needle, float f)
        {
            if (needle == null) return;
            needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-135f, 135f, Mathf.Clamp01(f)));
        }
    }
}

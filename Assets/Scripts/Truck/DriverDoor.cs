using UnityEngine;

namespace TruckCamper
{
    /// <summary>Водительская дверь: F — сесть за руль.</summary>
    public class DriverDoor : InteractableBehaviour
    {
        [SerializeField] private TruckCabin cabin;

        public override InteractKey Key => InteractKey.F;
        public override string GetPrompt(PlayerInteractor player) => cabin.Occupied ? null : "Сесть за руль";
        public override void Interact(PlayerInteractor player) => cabin.Enter(player);
    }
}

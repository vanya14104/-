using UnityEngine;

namespace TruckCamper
{
    /// <summary>Разъём на кузове (топливо, зарядка, вода, слив). Сюда подключают пистолет/шнур/шланг со станции и держат E.</summary>
    public class TruckPort : InteractableBehaviour
    {
        [SerializeField] private ResourceType resource;
        [SerializeField] private string label = "Разъём";

        public ResourceType Resource => resource;
        public override bool IsHold => true;

        public override string GetPrompt(PlayerInteractor player)
        {
            var c = player.Hands.Connector;
            if (c == null || c.Resource != resource) return null;
            return c.TransferPrompt();
        }

        public override string GetInfo(PlayerInteractor player)
        {
            var c = player.Hands.Connector;
            if (c != null && c.Resource != resource) return $"{label}: сюда это не подходит";
            return c == null ? label : null;
        }

        public override void InteractHold(PlayerInteractor player, float dt)
        {
            var c = player.Hands.Connector;
            if (c != null && c.Resource == resource) c.Transfer(dt);
        }
    }
}

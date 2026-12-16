using UnityEngine;

namespace TruckCamper
{
    /// <summary>Выключатель света в кузове.</summary>
    public class LightSwitch : InteractableBehaviour
    {
        [SerializeField] private TruckElectrics electrics;

        public override string GetPrompt(PlayerInteractor player) =>
            electrics.Interior ? "Выключить свет в кузове" : "Включить свет в кузове";

        public override void Interact(PlayerInteractor player)
        {
            if (!electrics.Interior && ResourceManager.Instance.Get(ResourceType.Charge) <= 0.0001f)
            {
                WarningCenter.Instance?.Toast("Нет заряда");
                return;
            }
            electrics.Interior = !electrics.Interior;
            player.Hands.GetComponent<AudioSource>()?.PlayOneShot(ProceduralAudio.Click);
        }
    }
}

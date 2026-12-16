using UnityEngine;

namespace TruckCamper
{
    /// <summary>Фары (L из кабины) и свет в кузове. Тратят заряд; без заряда гаснут.</summary>
    public class TruckElectrics : MonoBehaviour
    {
        [SerializeField] private TruckSettings settings;
        [SerializeField] private TruckCabin cabin;
        [SerializeField] private Light[] headlights;
        [SerializeField] private Light interiorLight;
        [SerializeField] private Renderer[] lensRenderers;

        public bool Headlights { get; set; }
        public bool Interior { get; set; }

        private void Update()
        {
            var input = PlayerInput.Instance;
            var res = ResourceManager.Instance;
            if (input != null && cabin != null && cabin.Occupied && input.LightsPressed && !CursorState.UiOpen)
                Headlights = !Headlights;

            bool hasCharge = res != null && res.Get(ResourceType.Charge) > 0.0001f;
            if ((Headlights || Interior) && !hasCharge)
            {
                Headlights = false;
                Interior = false;
                WarningCenter.Instance?.Toast("Нет заряда — свет выключен");
            }

            if (res != null)
            {
                float use = (Headlights ? settings.headlightChargePerSecond : 0f) + (Interior ? settings.interiorLightChargePerSecond : 0f);
                if (use > 0f) res.Add(ResourceType.Charge, -use * Time.deltaTime);
            }

            foreach (var l in headlights) if (l != null) l.enabled = Headlights;
            if (interiorLight != null) interiorLight.enabled = Interior;
            if (lensRenderers != null)
                foreach (var r in lensRenderers)
                    if (r != null) r.sharedMaterial = MaterialLibrary.Get(Headlights ? new Color(1f, 0.95f, 0.7f) : new Color(0.75f, 0.75f, 0.7f), Headlights);
        }
    }
}

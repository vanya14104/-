using UnityEngine;

namespace TruckCamper
{
    /// <summary>Колонка/зарядка/слив: берёшь пистолет, шнур или шланг, тянешь к разъёму грузовика и держишь E.</summary>
    public class ServiceStation : InteractableBehaviour
    {
        private const int HoseSegments = 14;

        [SerializeField] private StationDefinition definition;
        [Tooltip("Откуда выходит шланг")]
        [SerializeField] private Transform hoseStart;

        public ResourceType Resource => definition.resource;

        private PlayerHands holder;
        private LineRenderer line;
        private GameObject nozzleVisual;
        private float lastToast;

        private void Start()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.positionCount = HoseSegments;
            line.widthMultiplier = 0.05f;
            line.numCapVertices = 3;
            line.sharedMaterial = MaterialLibrary.Get(definition.hoseColor);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
        }

        public override string GetPrompt(PlayerInteractor player)
        {
            if (holder == null) return $"Взять {definition.connectorName} ({definition.displayName})";
            return holder == player.Hands ? $"Повесить {definition.connectorName} на место" : null;
        }

        public override string GetInfo(PlayerInteractor player)
        {
            if (definition.kind == StationKind.Refill)
                return $"{definition.displayName}: {definition.pricePerUnit:0.##} ₽ за ед.";
            return definition.displayName;
        }

        public override void Interact(PlayerInteractor player)
        {
            if (holder != null) { ReleaseConnector(); return; }
            var hands = player.Hands;
            if (hands.Held != null || hands.Connector != null)
            {
                WarningCenter.Instance?.Toast("Руки заняты");
                return;
            }
            holder = hands;
            hands.SetConnector(this);
            line.enabled = true;
            nozzleVisual = ItemFactory.MakeMesh(ItemShape.Box, new Vector3(0.08f, 0.1f, 0.24f), false, definition.color, hands.Anchor, Vector3.zero);
            hands.GetComponent<AudioSource>()?.PlayOneShot(ProceduralAudio.Click);
        }

        public void ReleaseConnector()
        {
            if (holder != null) holder.ClearConnector();
            holder = null;
            if (line != null) line.enabled = false;
            if (nozzleVisual != null) Destroy(nozzleVisual);
        }

        private void LateUpdate()
        {
            if (holder == null) return;
            Vector3 a = hoseStart.position;
            Vector3 b = holder.Anchor.position;
            if ((a - b).magnitude > GameBootstrap.Settings.hoseLength)
            {
                WarningCenter.Instance?.Toast("Шланг слишком короткий — отпущен");
                ReleaseConnector();
                return;
            }
            float sag = Mathf.Max(0.1f, 0.35f * (1f - (a - b).magnitude / GameBootstrap.Settings.hoseLength));
            for (int i = 0; i < HoseSegments; i++)
            {
                float t = i / (HoseSegments - 1f);
                line.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag * 2f);
            }
        }

        private void OnDisable() => ReleaseConnector();

        // ---------- Передача ресурса (вызывается разъёмом грузовика) ----------

        public string TransferPrompt()
        {
            var res = ResourceManager.Instance;
            if (definition.kind == StationKind.Drain)
                return res.Get(Resource) > 0.001f ? "Удерживайте — слив грязной воды" : "Грязной воды нет";

            if (res.GetMax(Resource) <= 0.001f) return "Нет ёмкости — постройте бак/аккумулятор";
            if (res.GetMax(Resource) - res.Get(Resource) <= 0.001f) return "Полностью заполнено";
            return $"Удерживайте — {definition.displayName} ({definition.pricePerUnit:0.##} ₽/ед.)";
        }

        public void Transfer(float dt)
        {
            var res = ResourceManager.Instance;
            var type = definition.resource;

            if (definition.kind == StationKind.Drain)
            {
                float take = Mathf.Min(definition.ratePerSecond * dt, res.Get(type));
                res.Add(type, -take);
                return;
            }

            float space = res.GetMax(type) - res.Get(type);
            if (space <= 0.001f) return;
            float units = Mathf.Min(definition.ratePerSecond * dt, space);
            if (definition.pricePerUnit > 0f)
            {
                float afford = res.Get(ResourceType.Materials) / definition.pricePerUnit;
                if (afford <= 0.001f)
                {
                    if (Time.time - lastToast > 2f)
                    {
                        lastToast = Time.time;
                        WarningCenter.Instance?.Toast("Не хватает денег");
                    }
                    return;
                }
                units = Mathf.Min(units, afford);
            }
            res.Add(type, units);
            res.Add(ResourceType.Materials, -units * definition.pricePerUnit);
        }
    }
}

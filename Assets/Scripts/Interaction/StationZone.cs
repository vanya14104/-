using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Триггер-зона точки на карте. Работает, когда грузовик стоит внутри; действие по F.</summary>
    public class StationZone : MonoBehaviour
    {
        public static readonly List<StationZone> All = new List<StationZone>();
        /// <summary>Зона, в которой сейчас находится грузовик.</summary>
        public static StationZone Current { get; private set; }

        [SerializeField] private StationDefinition definition;
        [SerializeField] private GameSettings settings;
        [SerializeField] private BoxCollider zone;

        private TruckController truck;
        private float cooldownEnd;

        public StationDefinition Definition => definition;
        public bool CanInteract { get; private set; }

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            if (Current == this) Current = null;
        }

        private void Start()
        {
            truck = FindFirstObjectByType<TruckController>();
        }

        private void Update()
        {
            if (truck == null) return;

            bool inside = IsTruckInside();
            if (inside) Current = this;
            else if (Current == this) Current = null;

            CanInteract = inside && truck.SpeedMs <= settings.maxInteractSpeedMs;
            if (!CanInteract) return;

            var input = GameInput.Instance;
            var res = ResourceManager.Instance;
            if (input == null || res == null) return;

            switch (definition.kind)
            {
                case StationKind.Refill:
                    if (input.InteractHeld) Refill(res);
                    break;
                case StationKind.Drain:
                    if (input.InteractPressed && res.Get(definition.resource) > 0.001f)
                    {
                        res.SetValue(definition.resource, 0f);
                        WarningCenter.Instance?.Toast("Грязная вода слита");
                    }
                    break;
                case StationKind.Scavenge:
                    if (input.InteractPressed && Time.time >= cooldownEnd)
                    {
                        int reward = Random.Range(definition.minReward, definition.maxReward + 1);
                        res.Add(ResourceType.Materials, reward);
                        cooldownEnd = Time.time + definition.cooldownSeconds;
                        WarningCenter.Instance?.Toast($"Найдено материалов: +{reward}");
                    }
                    break;
            }
        }

        private bool IsTruckInside()
        {
            Vector3 p = truck.transform.position;
            return (zone.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
        }

        private void Refill(ResourceManager res)
        {
            var type = definition.resource;
            float space = res.GetMax(type) - res.Get(type);
            if (space <= 0.001f) return;

            float units = Mathf.Min(definition.ratePerSecond * Time.deltaTime, space);
            if (definition.pricePerUnit > 0f)
                units = Mathf.Min(units, res.Get(ResourceType.Materials) / definition.pricePerUnit);
            if (units <= 0.0001f) return;

            res.Add(type, units);
            res.Add(ResourceType.Materials, -units * definition.pricePerUnit);
        }

        /// <summary>Текст подсказки для HUD.</summary>
        public string GetPrompt()
        {
            string name = definition.displayName;
            if (!CanInteract) return $"{name}: остановитесь, чтобы воспользоваться";

            var res = ResourceManager.Instance;
            switch (definition.kind)
            {
                case StationKind.Refill:
                {
                    var rd = res.GetDefinition(definition.resource);
                    string resName = rd != null ? rd.displayName : definition.resource.ToString();
                    if (res.GetMax(definition.resource) <= 0.001f)
                        return $"{name}: нет ёмкости для «{resName}» — установите бак/аккумулятор";
                    if (res.GetMax(definition.resource) - res.Get(definition.resource) <= 0.001f)
                        return $"{name}: «{resName}» — полностью";
                    if (definition.pricePerUnit > 0f && res.Get(ResourceType.Materials) <= 0.001f)
                        return $"{name}: не хватает материалов";
                    return $"Удерживайте F — {name} ({definition.pricePerUnit:0.##} мат. за ед.)";
                }
                case StationKind.Drain:
                    return res.Get(definition.resource) > 0.001f
                        ? $"Нажмите F — {name}"
                        : $"{name}: грязной воды нет";
                default:
                    float left = cooldownEnd - Time.time;
                    return left > 0f
                        ? $"{name}: пусто, новые материалы через {Mathf.CeilToInt(left)} с"
                        : $"Нажмите F — {name} (искать материалы)";
            }
        }
    }
}

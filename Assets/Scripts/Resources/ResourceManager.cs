using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Хранит текущие значения и максимумы всех ресурсов.</summary>
    [DefaultExecutionOrder(-100)]
    public class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }

        [SerializeField] private List<ResourceDefinition> definitions = new List<ResourceDefinition>();

        private readonly Dictionary<ResourceType, ResourceDefinition> byType = new Dictionary<ResourceType, ResourceDefinition>();
        private float[] values;
        private float[] maxes;

        public IReadOnlyList<ResourceDefinition> Definitions => definitions;

        private void Awake()
        {
            Instance = this;
            int count = Enum.GetValues(typeof(ResourceType)).Length;
            values = new float[count];
            maxes = new float[count];
            foreach (var def in definitions)
            {
                byType[def.type] = def;
                maxes[(int)def.type] = def.baseMax;
                values[(int)def.type] = Mathf.Min(def.startValue, def.baseMax);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public ResourceDefinition GetDefinition(ResourceType type)
        {
            byType.TryGetValue(type, out var def);
            return def;
        }

        public float Get(ResourceType type) => values[(int)type];
        public float GetMax(ResourceType type) => maxes[(int)type];
        public bool Has(ResourceType type, float amount) => values[(int)type] + 0.0001f >= amount;

        /// <summary>Добавляет (или отнимает) ресурс с учётом 0..max. Возвращает реальное изменение.</summary>
        public float Add(ResourceType type, float amount)
        {
            int i = (int)type;
            float before = values[i];
            values[i] = Mathf.Clamp(before + amount, 0f, maxes[i]);
            return values[i] - before;
        }

        public bool TryConsume(ResourceType type, float amount)
        {
            if (!Has(type, amount)) return false;
            Add(type, -amount);
            return true;
        }

        public void SetValue(ResourceType type, float value)
        {
            int i = (int)type;
            values[i] = Mathf.Clamp(value, 0f, maxes[i]);
        }

        /// <summary>Пересчёт максимумов: базовый максимум + ёмкость установленных модулей.</summary>
        public void RecalculateMax(IReadOnlyList<PlacedModule> modules)
        {
            foreach (var def in definitions)
                maxes[(int)def.type] = def.baseMax;

            foreach (var module in modules)
            {
                foreach (var bonus in module.Definition.capacityBonus)
                    maxes[(int)bonus.type] += bonus.amount;
            }

            for (int i = 0; i < values.Length; i++)
                values[i] = Mathf.Clamp(values[i], 0f, maxes[i]);
        }
    }
}

using System;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Считает работу готовых модулей: потребление, производство, ёмкости, проблемы и предупреждения.</summary>
    public class ModuleSimulator : MonoBehaviour
    {
        private const float Eps = 0.0001f;
        private float[] bonuses;

        private void Update()
        {
            var res = ResourceManager.Instance;
            var warnings = WarningCenter.Instance;
            if (res == null) return;
            if (bonuses == null) bonuses = new float[Enum.GetValues(typeof(ResourceType)).Length];
            Array.Clear(bonuses, 0, bonuses.Length);

            float dt = Time.deltaTime;
            float sun = DayNightCycle.Instance != null ? DayNightCycle.Instance.Sunlight : 1f;
            bool dirtyBlocked = false, noWater = false, noPower = false;
            string missingText = null;

            foreach (var site in ConstructionSite.All)
            {
                if (!site.IsComplete)
                {
                    site.Status = ModuleStatus.Idle;
                    continue;
                }
                var def = site.Def;
                foreach (var c in def.capacityBonus) bonuses[(int)c.type] += c.amount;

                site.Status = Evaluate(site, res, sun, out var missing);
                switch (site.Status)
                {
                    case ModuleStatus.DirtyFull: dirtyBlocked = true; break;
                    case ModuleStatus.NoWater: noWater = true; break;
                    case ModuleStatus.NoPower: noPower = true; break;
                    case ModuleStatus.MissingRequirement:
                        if (def.ProducesDirtyWater && missing != null && missing.HasCapacity(ResourceType.DirtyWater)) dirtyBlocked = true;
                        else if (missing != null) missingText = $"{def.displayName}: не подключено — нужен «{missing.displayName}»";
                        break;
                    case ModuleStatus.Working:
                        foreach (var c in def.consumption) res.Add(c.type, -c.amount * dt);
                        float scale = def.productionScalesWithSunlight ? sun : 1f;
                        foreach (var p in def.production) res.Add(p.type, p.amount * scale * dt);
                        break;
                }
            }

            res.SetBonuses(bonuses);

            if (warnings != null)
            {
                warnings.Set("drain", "Некуда сливать", dirtyBlocked);
                warnings.Set("nopower", "Нет заряда — электромодули отключены", noPower);
                warnings.Set("nowater", "Нет чистой воды", noWater);
                warnings.Set("req", missingText ?? "", missingText != null);
            }
        }

        private static ModuleStatus Evaluate(ConstructionSite site, ResourceManager res, float sun, out BlueprintDefinition missing)
        {
            var def = site.Def;
            missing = null;

            foreach (var req in def.requires)
            {
                if (!IsBuilt(req))
                {
                    missing = req;
                    return ModuleStatus.MissingRequirement;
                }
            }

            bool hasFunction = def.consumption.Length > 0 || def.production.Length > 0;
            if (!hasFunction) return ModuleStatus.Idle;
            if (def.toggleable && !site.Enabled) return ModuleStatus.Off;

            foreach (var c in def.consumption)
            {
                if (res.Get(c.type) > Eps) continue;
                if (c.type == ResourceType.Charge) return ModuleStatus.NoPower;
                if (c.type == ResourceType.CleanWater) return ModuleStatus.NoWater;
                return ModuleStatus.NoResource;
            }

            foreach (var p in def.production)
                if (p.type == ResourceType.DirtyWater && res.Get(p.type) >= res.GetMax(p.type) - Eps)
                    return ModuleStatus.DirtyFull;

            if (def.productionScalesWithSunlight && sun <= 0.01f) return ModuleStatus.Night;

            if (def.consumption.Length == 0)
            {
                bool canOutput = false;
                foreach (var p in def.production)
                    if (res.Get(p.type) < res.GetMax(p.type) - Eps) canOutput = true;
                if (!canOutput) return ModuleStatus.Idle;
            }
            return ModuleStatus.Working;
        }

        /// <summary>Сразу пересчитать максимумы ресурсов (после загрузки сохранения).</summary>
        public static void ApplyBonusesNow()
        {
            var res = ResourceManager.Instance;
            if (res == null) return;
            var b = new float[Enum.GetValues(typeof(ResourceType)).Length];
            foreach (var site in ConstructionSite.All)
            {
                if (!site.IsComplete) continue;
                foreach (var c in site.Def.capacityBonus) b[(int)c.type] += c.amount;
            }
            res.SetBonuses(b);
        }

        private static bool IsBuilt(BlueprintDefinition def)
        {
            foreach (var s in ConstructionSite.All)
                if (s.Def == def && s.IsComplete) return true;
            return false;
        }
    }
}

using UnityEngine;

namespace TruckCamper
{
    /// <summary>Каждый кадр считает работу модулей: потребление, производство, проблемы и предупреждения.</summary>
    public class ModuleSimulator : MonoBehaviour
    {
        private const float Epsilon = 0.0001f;

        private void Update()
        {
            var grid = BodyGrid.Instance;
            var res = ResourceManager.Instance;
            var warnings = WarningCenter.Instance;
            if (grid == null || res == null) return;

            float dt = Time.deltaTime;
            float sun = DayNightCycle.Instance != null ? DayNightCycle.Instance.Sunlight : 1f;

            bool dirtyBlocked = false, noWater = false, usesCharge = false;
            string missingText = null;

            var modules = grid.Modules;
            for (int i = 0; i < modules.Count; i++)
            {
                var m = modules[i];
                var def = m.Definition;
                if (def.UsesElectricity) usesCharge = true;

                m.Status = Evaluate(m, grid, res, sun);

                switch (m.Status)
                {
                    case ModuleStatus.DirtyFull:
                        dirtyBlocked = true;
                        break;
                    case ModuleStatus.MissingRequirement:
                        if (def.ProducesDirtyWater) dirtyBlocked = true;
                        else missingText = $"{def.displayName}: нужен «{def.requiredModule.displayName}»";
                        break;
                    case ModuleStatus.NoWater:
                        noWater = true;
                        break;
                    case ModuleStatus.Working:
                        Apply(def, res, sun, dt);
                        break;
                }

                bool dim = m.Status != ModuleStatus.Working && m.Status != ModuleStatus.Idle;
                m.SetDimmed(dim);
            }

            if (warnings != null)
            {
                warnings.Set("drain", "Некуда сливать", dirtyBlocked);
                warnings.Set("nopower", "Нет заряда — электромодули отключены",
                    usesCharge && res.Get(ResourceType.Charge) <= Epsilon);
                warnings.Set("nowater", "Нет чистой воды", noWater);
                warnings.Set("req", missingText ?? "", missingText != null);
            }
        }

        private static ModuleStatus Evaluate(PlacedModule m, BodyGrid grid, ResourceManager res, float sun)
        {
            var def = m.Definition;

            if (def.requiredModule != null && !grid.HasModule(def.requiredModule))
                return ModuleStatus.MissingRequirement;

            foreach (var c in def.consumption)
            {
                if (res.Get(c.type) <= Epsilon)
                {
                    if (c.type == ResourceType.Charge) return ModuleStatus.NoPower;
                    if (c.type == ResourceType.CleanWater) return ModuleStatus.NoWater;
                    return ModuleStatus.NoResource;
                }
            }

            foreach (var p in def.production)
            {
                if (p.type == ResourceType.DirtyWater && res.Get(p.type) >= res.GetMax(p.type) - Epsilon)
                    return ModuleStatus.DirtyFull;
            }

            if (def.productionScalesWithSunlight && sun <= 0.01f)
                return ModuleStatus.Night;

            if (def.consumption.Length == 0 && def.production.Length == 0)
                return ModuleStatus.Idle;

            // Только производство и хранилище уже полное — модуль простаивает
            if (def.consumption.Length == 0)
            {
                bool canOutput = false;
                foreach (var p in def.production)
                    if (res.Get(p.type) < res.GetMax(p.type) - Epsilon) canOutput = true;
                if (!canOutput) return ModuleStatus.Idle;
            }

            return ModuleStatus.Working;
        }

        private static void Apply(ModuleDefinition def, ResourceManager res, float sun, float dt)
        {
            foreach (var c in def.consumption)
                res.Add(c.type, -c.amount * dt);

            float scale = def.productionScalesWithSunlight ? sun : 1f;
            foreach (var p in def.production)
                res.Add(p.type, p.amount * scale * dt);
        }
    }
}

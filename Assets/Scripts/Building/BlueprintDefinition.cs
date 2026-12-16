using System;
using UnityEngine;

namespace TruckCamper
{
    public enum PlacementSurface { Floor, Roof }

    public enum ModuleStatus { Working, Idle, Off, NoPower, NoWater, NoResource, DirtyFull, MissingRequirement, Night }

    /// <summary>Нужная деталь стадии: тип и количество.</summary>
    [Serializable]
    public class StageRequirement
    {
        public ItemDefinition item;
        public int count = 1;
    }

    /// <summary>Кусок визуала, который появляется на стадии (примитив). Координаты — в рамке стройплощадки (метры).</summary>
    [Serializable]
    public class StagePiece
    {
        public ItemShape shape;
        public Vector3 position;
        public Vector3 euler;
        public Vector3 scale = new Vector3(0.1f, 0.1f, 0.1f);
        public Color color = Color.gray;
        public bool emissive;
    }

    /// <summary>Стадия сборки: детали, инструмент, время работы, визуальные куски.</summary>
    [Serializable]
    public class BlueprintStage
    {
        public string name = "Стадия";
        public StageRequirement[] requirements = new StageRequirement[0];
        [Tooltip("None — руками: стадия завершается сразу после установки всех деталей")]
        public ToolType tool = ToolType.None;
        public float workSeconds = 3f;
        public StagePiece[] pieces = new StagePiece[0];
    }

    /// <summary>Чертёж модуля: размер, стадии и эффекты готового модуля. Все числа баланса — здесь.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Blueprint", fileName = "Blueprint")]
    public class BlueprintDefinition : ScriptableObject
    {
        public string displayName = "Модуль";
        [TextArea] public string description;
        [Tooltip("Размер в клетках: x — вдоль кузова, y — поперёк")]
        public Vector2Int size = Vector2Int.one;
        public PlacementSurface surface = PlacementSurface.Floor;
        [Tooltip("Высота коллайдера стройплощадки (для прицеливания)")]
        public float colliderHeight = 0.9f;
        public BlueprintStage[] stages = new BlueprintStage[0];

        [Header("Готовый модуль: в секунду, пока работает")]
        public ResourceAmount[] consumption = new ResourceAmount[0];
        public ResourceAmount[] production = new ResourceAmount[0];
        [Header("Расширение максимумов ресурсов")]
        public ResourceAmount[] capacityBonus = new ResourceAmount[0];

        [Header("Условия")]
        public bool productionScalesWithSunlight;
        [Tooltip("Модуль включается/выключается на E")]
        public bool toggleable;
        public bool startsEnabled;
        [Tooltip("Без этих построенных модулей функция не работает (раковине нужны баки)")]
        public BlueprintDefinition[] requires = new BlueprintDefinition[0];
        public bool emitsLight;

        public bool UsesCharge
        {
            get { foreach (var c in consumption) if (c.type == ResourceType.Charge) return true; return false; }
        }

        public bool ProducesDirtyWater
        {
            get { foreach (var p in production) if (p.type == ResourceType.DirtyWater) return true; return false; }
        }

        public bool HasCapacity(ResourceType t)
        {
            foreach (var c in capacityBonus) if (c.type == t) return true;
            return false;
        }

        public int TotalParts(int stageIndex)
        {
            int total = 0;
            foreach (var r in stages[stageIndex].requirements) total += r.count;
            return total;
        }
    }
}

using UnityEngine;

namespace TruckCamper
{
    /// <summary>Описание модуля кузова. Все числа баланса лежат здесь.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Module", fileName = "Module")]
    public class ModuleDefinition : ScriptableObject
    {
        public string displayName = "Модуль";
        [TextArea] public string description;

        [Tooltip("Размер в клетках: x — вдоль кузова, y — поперёк")]
        public Vector2Int size = Vector2Int.one;
        [Tooltip("Цена в материалах (при удалении возвращается целиком)")]
        public float cost = 10f;

        [Header("В секунду, пока модуль работает")]
        public ResourceAmount[] consumption = new ResourceAmount[0];
        public ResourceAmount[] production = new ResourceAmount[0];

        [Header("Расширение максимумов ресурсов")]
        public ResourceAmount[] capacityBonus = new ResourceAmount[0];

        [Header("Условия")]
        [Tooltip("Производство зависит от солнца (ночью 0)")]
        public bool productionScalesWithSunlight;
        [Tooltip("Без этого модуля в кузове работать не будет (раковине нужен бак слива)")]
        public ModuleDefinition requiredModule;

        [Header("Вид")]
        public Color color = Color.white;
        public float height = 0.5f;

        /// <summary>Электромодуль — тратит заряд, отключается при нуле.</summary>
        public bool UsesElectricity
        {
            get
            {
                foreach (var c in consumption)
                    if (c.type == ResourceType.Charge) return true;
                return false;
            }
        }

        public bool ProducesDirtyWater
        {
            get
            {
                foreach (var p in production)
                    if (p.type == ResourceType.DirtyWater) return true;
                return false;
            }
        }
    }
}

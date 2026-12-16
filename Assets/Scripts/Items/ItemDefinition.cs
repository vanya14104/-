using UnityEngine;

namespace TruckCamper
{
    /// <summary>Описание предмета: вид (из примитивов), масса, цена, инструмент ли это.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Item", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        public string displayName = "Предмет";
        public ItemShape shape = ItemShape.Box;
        [Tooltip("Габариты в метрах (x,y,z)")]
        public Vector3 size = new Vector3(0.3f, 0.3f, 0.3f);
        [Tooltip("Цилиндр лежит вдоль оси Z (труба, шуруповёрт)")]
        public bool cylinderAlongZ;
        public Color color = Color.gray;
        public float mass = 2f;

        [Header("Вторая деталь вида (головка молотка, корпус и т.п.)")]
        public bool hasAccent;
        public Vector3 accentSize = new Vector3(0.1f, 0.1f, 0.1f);
        public Vector3 accentPosition;
        public Color accentColor = Color.black;

        [Header("Стопки и инструменты")]
        public bool stackable;
        public int maxStack = 1;
        public ToolType tool = ToolType.None;

        [Header("Экономика")]
        public float shopPrice = 10f;
        [Tooltip("Сколько платят на пункте приёма за штуку (0 — не принимают)")]
        public float scrapValue = 0f;
    }
}

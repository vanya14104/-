using UnityEngine;

namespace TruckCamper
{
    /// <summary>Общие настройки игры: сетка кузова, время суток, строительство, UI.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        [Header("Сетка кузова")]
        public int gridWidth = 6;      // клеток вдоль кузова
        public int gridHeight = 3;     // клеток поперёк кузова
        public float cellSize = 0.7f;  // метров на клетку
        public float moduleGap = 0.06f;

        [Header("Строительство")]
        public float maxBuildSpeedMs = 3f;
        public Color ghostOkColor = new Color(0.2f, 1f, 0.3f, 0.45f);
        public Color ghostBadColor = new Color(1f, 0.2f, 0.2f, 0.45f);
        public Color floorTileA = new Color(0.28f, 0.28f, 0.3f);
        public Color floorTileB = new Color(0.34f, 0.34f, 0.37f);
        public Material moduleMaterial;
        public Material ghostMaterial;

        [Header("Время суток")]
        public float dayLengthSeconds = 240f;
        [Range(0f, 1f)] public float startTimeOfDay = 0.1f;
        public Color dayAmbient = new Color(0.62f, 0.64f, 0.68f);
        public Color nightAmbient = new Color(0.08f, 0.09f, 0.16f);
        public Color daySky = new Color(0.55f, 0.75f, 0.95f);
        public Color nightSky = new Color(0.03f, 0.04f, 0.09f);

        [Header("Взаимодействие")]
        public float maxInteractSpeedMs = 1.5f;

        [Header("UI")]
        public float toastSeconds = 2.5f;
    }
}

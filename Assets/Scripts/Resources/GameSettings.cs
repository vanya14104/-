using UnityEngine;

namespace TruckCamper
{
    /// <summary>Общие настройки игры: игрок, сетка кузова, сборка, время суток, туман, UI.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        [Header("Игрок")]
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.6f;
        public float crouchSpeed = 1.6f;
        public float jumpHeight = 1.0f;
        public float gravity = 20f;
        public float climbSpeed = 2.2f;
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float mouseSensitivity = 0.1f;   // градусов на пиксель
        public float gamepadLookSpeed = 140f;   // градусов в секунду
        public float bobAmount = 0.035f;
        public float bobPerMeter = 1.4f;
        public float interactDistance = 2.5f;
        public float throwForce = 5f;
        public float seatLookYaw = 100f;

        [Header("Сетка кузова")]
        public int gridWidth = 6;      // клеток вдоль кузова
        public int gridHeight = 3;     // клеток поперёк кузова
        public float cellSize = 0.7f;

        [Header("Сборка")]
        public float disassembleSeconds = 1.2f;
        public float maxPlacementDistance = 5f;
        public Color holoOkColor = new Color(0.2f, 1f, 0.3f, 0.4f);
        public Color holoBadColor = new Color(1f, 0.2f, 0.2f, 0.4f);

        [Header("Станции")]
        public float hoseLength = 14f;

        [Header("Время суток")]
        public float dayLengthSeconds = 300f;
        [Range(0f, 1f)] public float startTimeOfDay = 0.1f;
        public Color dayAmbient = new Color(0.62f, 0.64f, 0.7f);
        public Color nightAmbient = new Color(0.1f, 0.11f, 0.2f);
        public Color daySky = new Color(0.55f, 0.75f, 0.95f);
        public Color nightSky = new Color(0.02f, 0.03f, 0.08f);
        public Color dayFog = new Color(0.7f, 0.8f, 0.9f);
        public Color nightFog = new Color(0.03f, 0.04f, 0.09f);
        public float fogDensity = 0.0035f;

        [Header("Материалы и физика")]
        public Material litMaterial;
        public Material holoMaterial;
        public PhysicsMaterial itemPhysics;

        [Header("UI")]
        public float toastSeconds = 2.5f;
    }
}

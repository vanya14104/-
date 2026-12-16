using UnityEngine;

namespace TruckCamper
{
    /// <summary>Учёт открытых окон (планшет, пауза). Пока окно открыто — курсор свободен, управление игроком выключено.</summary>
    public class CursorState : MonoBehaviour
    {
        private static int openCount;
        public static bool UiOpen => openCount > 0;

        public static void Open() => openCount++;
        public static void Close() => openCount = Mathf.Max(0, openCount - 1);

        private void Awake() => openCount = 0;

        private void Update()
        {
            bool free = UiOpen;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}

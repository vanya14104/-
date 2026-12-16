using UnityEngine;

namespace TruckCamper
{
    /// <summary>Самый ранний объект сцены: даёт всем статический доступ к настройкам и каталогу.</summary>
    [DefaultExecutionOrder(-500)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private GameCatalog catalog;

        public static GameSettings Settings { get; private set; }
        public static GameCatalog Catalog { get; private set; }

        private void Awake()
        {
            Settings = settings;
            Catalog = catalog;
            Time.timeScale = 1f;
        }
    }
}

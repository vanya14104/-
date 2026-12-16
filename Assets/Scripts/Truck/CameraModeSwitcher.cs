using UnityEngine;

namespace TruckCamper
{
    /// <summary>Переключает Cinemachine-камеры: следящая (по умолчанию) и вид в кузов (режим строительства).</summary>
    public class CameraModeSwitcher : MonoBehaviour
    {
        [SerializeField] private BuildModeController build;
        [Tooltip("Объект с CinemachineCamera, смотрящей в кузов. Включённая — становится активной (более свежая при равном приоритете).")]
        [SerializeField] private GameObject buildCamera;

        private void OnEnable()
        {
            if (build == null) return;
            build.ModeChanged += OnModeChanged;
            OnModeChanged(build.IsBuilding);
        }

        private void OnDisable()
        {
            if (build != null) build.ModeChanged -= OnModeChanged;
        }

        private void OnModeChanged(bool building)
        {
            if (buildCamera != null) buildCamera.SetActive(building);
        }
    }
}

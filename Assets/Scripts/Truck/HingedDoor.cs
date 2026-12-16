using UnityEngine;

namespace TruckCamper
{
    /// <summary>Распашная дверь (задние двери кузова): E открыть/закрыть, плавная анимация. Коллайдер двери — в дочерних объектах.</summary>
    public class HingedDoor : InteractableBehaviour
    {
        [SerializeField] private string label = "дверь";
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float speed = 110f;
        [Tooltip("Свой звук двери (необязательно)")]
        [SerializeField] private AudioClip customSound;

        public bool IsOpen { get; set; }
        private float angle;
        private AudioSource audioSource;

        private void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 3f;
        }

        private void Update()
        {
            float target = IsOpen ? openAngle : 0f;
            angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        public override string GetPrompt(PlayerInteractor player) => IsOpen ? $"Закрыть {label}" : $"Открыть {label}";

        public override void Interact(PlayerInteractor player)
        {
            IsOpen = !IsOpen;
            audioSource.PlayOneShot(customSound != null ? customSound : ProceduralAudio.Thud);
        }

        public void SetOpenInstant(bool open)
        {
            IsOpen = open;
            angle = open ? openAngle : 0f;
        }
    }
}

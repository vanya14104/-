using UnityEngine;

namespace TruckCamper
{
    /// <summary>Звук двигателя: высота зависит от оборотов (скорость + газ), громкость — от газа.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class EngineAudio : MonoBehaviour
    {
        [Tooltip("Свой клип двигателя (необязательно). Пусто — генерируется кодом.")]
        [SerializeField] private AudioClip customClip;
        [SerializeField] private TruckController truck;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.clip = customClip != null ? customClip : ProceduralAudio.Engine;
            source.loop = true;
            source.spatialBlend = 1f;
            source.minDistance = 4f;
            source.maxDistance = 60f;
            source.playOnAwake = false;
        }

        private void Update()
        {
            bool running = truck.EngineRunning;
            if (running && !source.isPlaying) source.Play();
            if (!running && source.isPlaying) source.Stop();
            if (!running) return;

            source.pitch = Mathf.Lerp(0.55f, 2.2f, truck.Rpm01);
            source.volume = Mathf.Lerp(0.25f, 0.7f, truck.Throttle01);
        }
    }
}

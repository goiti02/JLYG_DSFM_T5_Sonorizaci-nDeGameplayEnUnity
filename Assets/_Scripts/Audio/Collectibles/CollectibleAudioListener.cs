using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Listener desacoplado para reproducir el sonido de recolección al recibir AudioEventBus.OnCollectiblePicked.
    /// </summary>
    public class CollectibleAudioListener : MonoBehaviour
    {
        [SerializeField] private SoundConfig pickupSound = new SoundConfig
        {
            bus = AudioBus.FX,
            randomizePitch = true,
            minPitch = 0.95f,
            maxPitch = 1.08f
        };

        private void OnEnable()
        {
            AudioEventBus.OnCollectiblePicked += HandleCollectiblePicked;
        }

        private void OnDisable()
        {
            AudioEventBus.OnCollectiblePicked -= HandleCollectiblePicked;
        }

        private void HandleCollectiblePicked(Vector3 position, int amount)
        {
            if (pickupSound == null || !pickupSound.IsValid) return;
            AudioEventBus.RaisePlaySound(pickupSound, position);
        }
    }
}

using UnityEngine;
using UnityEngine.Audio;
using VolumetricAudio;

namespace AudioSystem
{
    /// <summary>
    /// Emisor ambiental 3D reutilizable en bucle mediante SoundConfig.
    /// Compatible tanto con AudioSource estándar como con VA_AudioSource de Volumetric Audio.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientSoundEmitter : MonoBehaviour
    {
        [SerializeField] private SoundConfig ambientSound = new SoundConfig
        {
            bus = AudioBus.Environment,
            loop = true,
            spatialBlend = 1f,
            minDistance = 1.5f,
            maxDistance = 14f,
            volume = 0.75f
        };

        [Tooltip("Desfase aleatorio inicial en el clip para evitar cancelaciones de fase entre fuentes repetidas (ej. antorchas).")]
        [SerializeField] private bool randomizeStartOffset = true;

        private AudioSource _audioSource;
        private VA_AudioSource _vaSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _vaSource = GetComponent<VA_AudioSource>();
        }

        private void Start()
        {
            if (ambientSound == null || !ambientSound.IsValid) return;

            AudioMixerGroup group = AudioManager.Instance != null
                ? AudioManager.Instance.GetMixerGroup(ambientSound.bus)
                : null;

            ambientSound.ApplyTo(_audioSource, group);
            _audioSource.loop = true;

            if (_vaSource != null)
            {
                _vaSource.BaseVolume = ambientSound.volume;
            }

            if (randomizeStartOffset && _audioSource.clip != null && _audioSource.clip.length > 0.05f)
            {
                _audioSource.time = Random.Range(0f, _audioSource.clip.length);
            }

            _audioSource.Play();
        }
    }
}

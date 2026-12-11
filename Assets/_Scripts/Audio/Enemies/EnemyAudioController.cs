using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    /// <summary>
    /// Controlador modular de audio para enemigos.
    /// Escucha los eventos de BasicEnemy para reproducir ataque, daño y muerte (vía pool al destruirse).
    /// </summary>
    [RequireComponent(typeof(BasicEnemy))]
    [RequireComponent(typeof(AudioSource))]
    public class EnemyAudioController : MonoBehaviour
    {
        [Header("Enemy Sound Configs")]
        [SerializeField] private SoundConfig attackSound = new SoundConfig { bus = AudioBus.FX, spatialBlend = 1f, randomizePitch = true };
        [SerializeField] private SoundConfig hurtSound = new SoundConfig { bus = AudioBus.FX, spatialBlend = 1f, randomizePitch = true };
        [SerializeField] private SoundConfig deathSound = new SoundConfig { bus = AudioBus.FX, spatialBlend = 1f, randomizePitch = true };

        private BasicEnemy _enemy;
        private AudioSource _audioSource;

        private void Awake()
        {
            _enemy = GetComponent<BasicEnemy>();
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }

        private void OnEnable()
        {
            if (_enemy == null) return;
            _enemy.Attacked += HandleAttacked;
            _enemy.Damaged += HandleDamaged;
            _enemy.Died += HandleDied;
        }

        private void OnDisable()
        {
            if (_enemy == null) return;
            _enemy.Attacked -= HandleAttacked;
            _enemy.Damaged -= HandleDamaged;
            _enemy.Died -= HandleDied;
        }

        private void HandleAttacked()
        {
            PlayLocal(attackSound);
            AudioEventBus.RaiseEnemyAttacked(transform.position);
        }

        private void HandleDamaged(int damage)
        {
            PlayLocal(hurtSound);
            AudioEventBus.RaiseEnemyDamaged(transform.position, damage);
        }

        private void HandleDied()
        {
            // Se reproduce en el pool global para no cortarse cuando BasicEnemy destruye este GameObject.
            AudioEventBus.RaisePlaySound(deathSound, transform.position);
            AudioEventBus.RaiseEnemyDied(transform.position);
        }

        private void PlayLocal(SoundConfig config)
        {
            if (config == null || !config.IsValid || _audioSource == null) return;

            AudioMixerGroup group = AudioManager.Instance != null
                ? AudioManager.Instance.GetMixerGroup(config.bus)
                : null;

            AudioManager.ConfigureAndPlayOneShot(_audioSource, config, group);
        }
    }
}

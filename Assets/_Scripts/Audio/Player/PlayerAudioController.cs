using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    /// <summary>
    /// Controlador modular de audio del jugador.
    /// Se suscribe a IPlayerController y AudioEventBus, expone métodos públicos para Animation Events
    /// (PlayAttackSound, PlayFootstep) y resuelve pasos dinámicos según el suelo usando SurfaceAudioDatabase.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PlayerAudioController : MonoBehaviour
    {
        [Header("Action Sounds")]
        [SerializeField] private SoundConfig jumpSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig doubleJumpSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig dashSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig attackSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig hurtSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig defaultLandSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };
        [SerializeField] private SoundConfig defaultFootstepSound = new SoundConfig { bus = AudioBus.FX, randomizePitch = true };

        [Header("Attack Trigger Mode")]
        [Tooltip("Si está activo, el sonido de ataque se dispara mediante Animation Event (PlayAttackSound). Si no, se dispara al evento IPlayerController.Attacked.")]
        [SerializeField] private bool useAnimationEventForAttack = true;

        [Header("Footsteps & Surface Detection")]
        [SerializeField] private SurfaceAudioDatabase surfaceDatabase;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(0.1f)] private float groundRayDistance = 1.6f;
        [SerializeField, Min(0.01f)] private float minHorizontalInputForStep = 0.1f;
        [SerializeField, Min(0.05f)] private float minFootstepInterval = 0.18f;
        [SerializeField, Min(0.5f)] private float minImpactForLandSound = 1.5f;

        private IPlayerController _player;
        private Collider2D _playerCollider;
        private AudioSource _audioSource;
        private bool _grounded = true;
        private float _lastFootstepTime = float.NegativeInfinity;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;

            _player = GetComponentInParent<IPlayerController>();
            _playerCollider = GetComponentInParent<Collider2D>();

            if (_playerCollider != null)
            {
                // Excluye automáticamente la capa del propio jugador para evitar auto-colisiones en el Raycast.
                int playerLayerBit = 1 << _playerCollider.gameObject.layer;
                if ((groundLayers.value & playerLayerBit) != 0)
                {
                    groundLayers.value &= ~playerLayerBit;
                }
            }
        }

        private void OnEnable()
        {
            if (_player != null)
            {
                _player.Jumped += HandleJumped;
                _player.Dashed += HandleDashed;
                _player.GroundedChanged += HandleGroundedChanged;
                _player.Attacked += HandleAttackedEvent;
            }

            AudioEventBus.OnPlayerDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            if (_player != null)
            {
                _player.Jumped -= HandleJumped;
                _player.Dashed -= HandleDashed;
                _player.GroundedChanged -= HandleGroundedChanged;
                _player.Attacked -= HandleAttackedEvent;
            }

            AudioEventBus.OnPlayerDamaged -= HandlePlayerDamaged;
        }

        #region Public Methods for Animation Events

        /// <summary>
        /// Invocado desde Animation Event en los clips de ataque (Attack1 / Attack2).
        /// </summary>
        public void PlayAttackSound()
        {
            PlayOneShot(attackSound);
        }

        /// <summary>
        /// Invocado desde Animation Event en los frames de pisada del clip Run.
        /// </summary>
        public void PlayFootstep()
        {
            if (!_grounded) return;
            if (_player != null && Mathf.Abs(_player.FrameInput.x) < minHorizontalInputForStep) return;
            if (Time.time < _lastFootstepTime + minFootstepInterval) return;

            _lastFootstepTime = Time.time;

            SoundConfig stepConfig = ResolveFootstepConfig();
            PlayOneShot(stepConfig);
        }

        #endregion

        #region Event Handlers

        private void HandleJumped()
        {
            SoundConfig config = (!_grounded && doubleJumpSound.IsValid) ? doubleJumpSound : jumpSound;
            PlayOneShot(config);
        }

        private void HandleDashed()
        {
            PlayOneShot(dashSound);
        }

        private void HandleAttackedEvent()
        {
            if (!useAnimationEventForAttack)
            {
                PlayAttackSound();
            }
        }

        private void HandleGroundedChanged(bool grounded, float impactVelocity)
        {
            _grounded = grounded;
            if (!grounded || impactVelocity < minImpactForLandSound) return;

            SoundConfig landConfig = ResolveLandConfig();
            PlayOneShot(landConfig);
        }

        private void HandlePlayerDamaged(Vector3 position, int damage)
        {
            PlayOneShot(hurtSound);
        }

        #endregion

        #region Surface Resolution & Playback Helpers

        private RaycastHit2D RaycastGround()
        {
            Vector2 origin = _playerCollider != null
                ? new Vector2(_playerCollider.bounds.center.x, _playerCollider.bounds.min.y + 0.1f)
                : (Vector2)transform.position;

            bool prevQueries = Physics2D.queriesStartInColliders;
            Physics2D.queriesStartInColliders = false;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundRayDistance, groundLayers);
            Physics2D.queriesStartInColliders = prevQueries;
            return hit;
        }

        private SoundConfig ResolveFootstepConfig()
        {
            if (surfaceDatabase != null)
            {
                RaycastHit2D hit = RaycastGround();
                SurfaceAudioData surface = surfaceDatabase.ResolveSurface(hit);
                if (surface != null)
                {
                    SoundConfig surfaceStep = surface.GetRandomFootstep();
                    if (surfaceStep != null && surfaceStep.IsValid)
                        return surfaceStep;
                }
            }

            return defaultFootstepSound;
        }

        private SoundConfig ResolveLandConfig()
        {
            if (surfaceDatabase != null)
            {
                RaycastHit2D hit = RaycastGround();
                SurfaceAudioData surface = surfaceDatabase.ResolveSurface(hit);
                if (surface != null && surface.landSound != null && surface.landSound.IsValid)
                {
                    return surface.landSound;
                }
            }

            return defaultLandSound;
        }

        private void PlayOneShot(SoundConfig config)
        {
            if (config == null || !config.IsValid || _audioSource == null) return;

            AudioMixerGroup group = AudioManager.Instance != null
                ? AudioManager.Instance.GetMixerGroup(config.bus)
                : null;

            AudioManager.ConfigureAndPlayOneShot(_audioSource, config, group);
        }

        #endregion
    }
}

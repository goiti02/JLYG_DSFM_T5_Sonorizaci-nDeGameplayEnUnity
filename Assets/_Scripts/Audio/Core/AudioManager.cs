using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    /// <summary>
    /// Gestor central de audio modular y desacoplado.
    /// Administra un pool de AudioSources para SoundConfig, resuelve AudioMixerGroups,
    /// escucha al AudioEventBus y persiste los volúmenes del AudioMixer en PlayerPrefs.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer & Groups")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioMixerGroup masterGroup;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup environmentGroup;
        [SerializeField] private AudioMixerGroup fxGroup;

        [Header("One-Shot Pool")]
        [SerializeField, Min(1)] private int initialPoolSize = 16;
        [SerializeField, Min(1)] private int maxPoolSize = 32;

        [Header("Default Volumes (0-1)")]
        [SerializeField, Range(0f, 1f)] private float defaultMasterVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float defaultMusicVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float defaultEnvironmentVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float defaultFXVolume = 1f;

        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private readonly Dictionary<AudioBus, float> _cachedVolumes = new Dictionary<AudioBus, float>();
        private Transform _poolRoot;

        public AudioMixer MainMixer => mainMixer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializePool();
        }

        private void OnEnable()
        {
            AudioEventBus.OnPlaySound += HandlePlaySound;
            AudioEventBus.OnPlaySoundOnSource += HandlePlaySoundOnSource;
        }

        private void Start()
        {
            // Se aplica en Start para garantizar que el AudioMixer haya completado su inicialización en Unity.
            LoadAllVolumes();
        }

        private void OnDisable()
        {
            AudioEventBus.OnPlaySound -= HandlePlaySound;
            AudioEventBus.OnPlaySoundOnSource -= HandlePlaySoundOnSource;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializePool()
        {
            if (_poolRoot == null)
            {
                GameObject rootObj = new GameObject("AudioSourcePool");
                rootObj.transform.SetParent(transform, false);
                _poolRoot = rootObj.transform;
            }

            for (int i = 0; i < initialPoolSize; i++)
            {
                _pool.Add(CreatePooledSource(i));
            }
        }

        private AudioSource CreatePooledSource(int index)
        {
            GameObject go = new GameObject($"PooledAudioSource_{index:D2}");
            go.transform.SetParent(_poolRoot, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private AudioSource GetAvailableSource()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null && !_pool[i].isPlaying)
                {
                    return _pool[i];
                }
            }

            if (_pool.Count < maxPoolSize)
            {
                AudioSource expanded = CreatePooledSource(_pool.Count);
                _pool.Add(expanded);
                return expanded;
            }

            // Si el pool alcanzó el máximo, reutiliza la primera fuente libre por prioridad/antigüedad
            return _pool.Count > 0 ? _pool[0] : null;
        }

        public AudioMixerGroup GetMixerGroup(AudioBus bus) => bus switch
        {
            AudioBus.Master => masterGroup,
            AudioBus.Music => musicGroup != null ? musicGroup : masterGroup,
            AudioBus.Environment => environmentGroup != null ? environmentGroup : masterGroup,
            AudioBus.FX => fxGroup != null ? fxGroup : masterGroup,
            _ => masterGroup
        };

        /// <summary>
        /// Reproduce un SoundConfig utilizando una fuente del pool en la posición indicada.
        /// </summary>
        public AudioSource PlaySound(SoundConfig config, Vector3 position = default)
        {
            if (config == null || !config.IsValid) return null;

            AudioSource source = GetAvailableSource();
            if (source == null) return null;

            source.transform.position = position;
            ConfigureAndPlay(source, config, GetMixerGroup(config.bus));
            return source;
        }

        /// <summary>
        /// Reproduce un SoundConfig sobre un AudioSource externo existente.
        /// </summary>
        public void PlaySoundOnSource(SoundConfig config, AudioSource targetSource)
        {
            if (config == null || !config.IsValid || targetSource == null) return;
            ConfigureAndPlay(targetSource, config, GetMixerGroup(config.bus));
        }

        /// <summary>
        /// Helper reutilizable que aplica un SoundConfig a un AudioSource y lanza la reproducción.
        /// </summary>
        public static void ConfigureAndPlay(AudioSource source, SoundConfig config, AudioMixerGroup fallbackGroup = null)
        {
            if (source == null || config == null || !config.IsValid) return;

            config.ApplyTo(source, fallbackGroup);
            if (source.clip == null) return;

            if (config.loop)
            {
                source.Play();
            }
            else
            {
                // Play() preserva el clip asignado, pitch, spatialBlend y loop=false de SoundConfig
                // evitando solapamientos incorrectos sobre fuentes dedicadas del pool.
                source.Stop();
                source.Play();
            }
        }

        /// <summary>
        /// Helper para disparar un sonido sin crear solapamientos destructivos en una fuente compartida (ej. pasos rápidos).
        /// </summary>
        public static void ConfigureAndPlayOneShot(AudioSource source, SoundConfig config, AudioMixerGroup fallbackGroup = null)
        {
            if (source == null || config == null || !config.IsValid) return;

            AudioClip clip = config.GetClip();
            if (clip == null) return;

            source.outputAudioMixerGroup = config.mixerGroupOverride != null ? config.mixerGroupOverride : fallbackGroup;
            source.pitch = config.GetEffectivePitch();
            source.spatialBlend = Mathf.Clamp01(config.spatialBlend);
            source.minDistance = Mathf.Max(0.01f, config.minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.01f, config.maxDistance);
            source.rolloffMode = config.rolloffMode;
            source.priority = Mathf.Clamp(config.priority, 0, 256);
            source.bypassReverbZones = config.bypassReverbZones;
            source.ignoreListenerPause = config.ignoreListenerPause;

            source.PlayOneShot(clip, Mathf.Clamp01(config.volume));
        }

        #region AudioMixer Volume & PlayerPrefs

        public void SetBusVolume(AudioBus bus, float linear01, bool saveToPrefs = true)
        {
            float clamped = Mathf.Clamp01(linear01);
            _cachedVolumes[bus] = clamped;

            if (mainMixer != null)
            {
                string param = AudioMixerParams.GetExposedParamName(bus);
                float db = AudioMixerParams.LinearToDecibels(clamped);
                mainMixer.SetFloat(param, db);
            }

            if (saveToPrefs)
            {
                PlayerPrefs.SetFloat(AudioMixerParams.GetPrefsKey(bus), clamped);
            }
        }

        public float GetBusVolume(AudioBus bus)
        {
            if (_cachedVolumes.TryGetValue(bus, out float cached))
            {
                return cached;
            }

            string key = AudioMixerParams.GetPrefsKey(bus);
            float fallback = GetDefaultVolume(bus);
            float loaded = PlayerPrefs.GetFloat(key, fallback);
            _cachedVolumes[bus] = Mathf.Clamp01(loaded);
            return _cachedVolumes[bus];
        }

        public void LoadAllVolumes()
        {
            SetBusVolume(AudioBus.Master, PlayerPrefs.GetFloat(AudioMixerParams.MasterPrefsKey, defaultMasterVolume), false);
            SetBusVolume(AudioBus.Music, PlayerPrefs.GetFloat(AudioMixerParams.MusicPrefsKey, defaultMusicVolume), false);
            SetBusVolume(AudioBus.Environment, PlayerPrefs.GetFloat(AudioMixerParams.EnvironmentPrefsKey, defaultEnvironmentVolume), false);
            SetBusVolume(AudioBus.FX, PlayerPrefs.GetFloat(AudioMixerParams.FXPrefsKey, defaultFXVolume), false);
        }

        public void SaveAllVolumes()
        {
            PlayerPrefs.Save();
        }

        public void ResetVolumesToDefault()
        {
            SetBusVolume(AudioBus.Master, defaultMasterVolume, true);
            SetBusVolume(AudioBus.Music, defaultMusicVolume, true);
            SetBusVolume(AudioBus.Environment, defaultEnvironmentVolume, true);
            SetBusVolume(AudioBus.FX, defaultFXVolume, true);
            PlayerPrefs.Save();
        }

        private float GetDefaultVolume(AudioBus bus) => bus switch
        {
            AudioBus.Master => defaultMasterVolume,
            AudioBus.Music => defaultMusicVolume,
            AudioBus.Environment => defaultEnvironmentVolume,
            AudioBus.FX => defaultFXVolume,
            _ => 1f
        };

        #endregion

        private void HandlePlaySound(SoundConfig config, Vector3 position)
        {
            PlaySound(config, position);
        }

        private void HandlePlaySoundOnSource(SoundConfig config, AudioSource targetSource)
        {
            PlaySoundOnSource(config, targetSource);
        }
    }
}

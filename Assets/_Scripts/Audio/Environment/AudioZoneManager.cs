using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    /// <summary>
    /// Gestiona las zonas activas de música y ambiente aplicando crossfade suave en doble canal (A/B).
    /// </summary>
    public class AudioZoneManager : MonoBehaviour
    {
        public static AudioZoneManager Instance { get; private set; }

        [Header("Zona Inicial por Defecto")]
        [SerializeField] private AudioZoneProfile defaultZone;

        private readonly List<AudioZoneProfile> _activeZones = new List<AudioZoneProfile>();

        private AudioSource _musicA;
        private AudioSource _musicB;
        private bool _usingMusicA = true;
        private Coroutine _musicFadeCoroutine;

        private AudioSource _envA;
        private AudioSource _envB;
        private bool _usingEnvA = true;
        private Coroutine _envFadeCoroutine;

        private AudioZoneProfile _currentZone;

        public AudioZoneProfile CurrentZone => _currentZone;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _musicA = CreateChannelSource("ZoneMusic_A");
            _musicB = CreateChannelSource("ZoneMusic_B");
            _envA = CreateChannelSource("ZoneEnv_A");
            _envB = CreateChannelSource("ZoneEnv_B");
        }

        private void Start()
        {
            if (_currentZone == null && defaultZone != null)
            {
                ApplyZone(defaultZone);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private AudioSource CreateChannelSource(string objectName)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public void EnterZone(AudioZoneProfile profile)
        {
            if (profile == null) return;

            _activeZones.Remove(profile);
            _activeZones.Add(profile);
            EvaluateActiveZone();
        }

        public void ExitZone(AudioZoneProfile profile)
        {
            if (profile == null) return;

            _activeZones.Remove(profile);
            EvaluateActiveZone();
        }

        private void EvaluateActiveZone()
        {
            AudioZoneProfile best = defaultZone;
            int bestPriority = int.MinValue;

            // El último añadido con mayor prioridad gana.
            for (int i = 0; i < _activeZones.Count; i++)
            {
                AudioZoneProfile candidate = _activeZones[i];
                if (candidate == null) continue;

                if (candidate.priority >= bestPriority)
                {
                    bestPriority = candidate.priority;
                    best = candidate;
                }
            }

            if (best != null && best != _currentZone)
            {
                ApplyZone(best);
            }
        }

        private void ApplyZone(AudioZoneProfile zone)
        {
            _currentZone = zone;
            float fadeDuration = Mathf.Max(0.05f, zone.crossfadeDuration);

            AudioMixerGroup musicGroup = AudioManager.Instance != null ? AudioManager.Instance.GetMixerGroup(AudioBus.Music) : null;
            AudioMixerGroup envGroup = AudioManager.Instance != null ? AudioManager.Instance.GetMixerGroup(AudioBus.Environment) : null;

            CrossfadeChannel(
                zone.musicTrack,
                musicGroup,
                fadeDuration,
                ref _musicA,
                ref _musicB,
                ref _usingMusicA,
                ref _musicFadeCoroutine);

            CrossfadeChannel(
                zone.ambientTrack,
                envGroup,
                fadeDuration,
                ref _envA,
                ref _envB,
                ref _usingEnvA,
                ref _envFadeCoroutine);

            AudioEventBus.RaiseZoneChanged(zone.zoneId);
        }

        private void CrossfadeChannel(
            SoundConfig targetConfig,
            AudioMixerGroup defaultGroup,
            float duration,
            ref AudioSource sourceA,
            ref AudioSource sourceB,
            ref bool usingA,
            ref Coroutine activeCoroutine)
        {
            AudioSource current = usingA ? sourceA : sourceB;
            AudioSource next = usingA ? sourceB : sourceA;

            AudioClip nextClip = targetConfig != null ? targetConfig.GetClip() : null;

            // Si ya está sonando exactamente el mismo clip, solo ajusta su volumen suavemente sin reiniciar pista.
            if (current.isPlaying && current.clip != null && current.clip == nextClip)
            {
                if (activeCoroutine != null) StopCoroutine(activeCoroutine);
                float targetVol = targetConfig != null ? targetConfig.volume : 0f;
                activeCoroutine = StartCoroutine(FadeVolumeRoutine(current, next, targetVol, duration, false));
                return;
            }

            usingA = !usingA;

            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
            }

            if (targetConfig == null || nextClip == null)
            {
                activeCoroutine = StartCoroutine(FadeOutOnlyRoutine(current, next, duration));
                return;
            }

            targetConfig.ApplyTo(next, defaultGroup);
            next.loop = true;
            next.volume = 0f;
            next.Play();

            activeCoroutine = StartCoroutine(FadeVolumeRoutine(next, current, Mathf.Clamp01(targetConfig.volume), duration, true));
        }

        private static IEnumerator FadeVolumeRoutine(AudioSource fadeInSource, AudioSource fadeOutSource, float targetVolume, float duration, bool stopFadeOut)
        {
            float startInVol = fadeInSource.volume;
            float startOutVol = fadeOutSource != null ? fadeOutSource.volume : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                fadeInSource.volume = Mathf.Lerp(startInVol, targetVolume, t);
                if (fadeOutSource != null && fadeOutSource.isPlaying)
                {
                    fadeOutSource.volume = Mathf.Lerp(startOutVol, 0f, t);
                }

                yield return null;
            }

            fadeInSource.volume = targetVolume;
            if (fadeOutSource != null && stopFadeOut)
            {
                fadeOutSource.volume = 0f;
                fadeOutSource.Stop();
            }
        }

        private static IEnumerator FadeOutOnlyRoutine(AudioSource sourceToFade, AudioSource otherSource, float duration)
        {
            float startVol = sourceToFade != null ? sourceToFade.volume : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (sourceToFade != null && sourceToFade.isPlaying)
                {
                    sourceToFade.volume = Mathf.Lerp(startVol, 0f, t);
                }
                yield return null;
            }

            if (sourceToFade != null)
            {
                sourceToFade.volume = 0f;
                sourceToFade.Stop();
            }

            if (otherSource != null)
            {
                otherSource.volume = 0f;
                otherSource.Stop();
            }
        }
    }
}

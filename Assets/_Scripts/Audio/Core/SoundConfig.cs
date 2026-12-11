using System;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    /// <summary>
    /// Configuración serializable reutilizable para cualquier sonido del proyecto.
    /// Encapsula clip(s), volumen, pitch (fijo o aleatorio), loop y parámetros espaciales 2D/3D.
    /// </summary>
    [Serializable]
    public class SoundConfig
    {
        [Header("Clip")]
        [Tooltip("Clip principal del sonido.")]
        public AudioClip clip;

        [Tooltip("Variaciones opcionales. Si hay elementos válidos, se elige uno aleatoriamente.")]
        public AudioClip[] variations;

        [Header("Routing")]
        [Tooltip("Bus del AudioMixer por defecto si no se especifica un grupo explícito.")]
        public AudioBus bus = AudioBus.FX;

        [Tooltip("Opcional: sobrescribe el AudioMixerGroup resuelto automáticamente por el AudioBus.")]
        public AudioMixerGroup mixerGroupOverride;

        [Header("Playback")]
        [Range(0f, 1f)]
        public float volume = 1f;

        [Range(0.1f, 3f)]
        public float pitch = 1f;

        [Tooltip("Si está activo, calcula el pitch aleatoriamente entre minPitch y maxPitch en cada reproducción.")]
        public bool randomizePitch = false;

        [Range(0.1f, 3f)]
        public float minPitch = 0.92f;

        [Range(0.1f, 3f)]
        public float maxPitch = 1.08f;

        public bool loop = false;

        [Range(0, 256)]
        public int priority = 128;

        [Header("Spatial 2D / 3D")]
        [Tooltip("0 = 2D puro, 1 = 3D espacializado.")]
        [Range(0f, 1f)]
        public float spatialBlend = 0f;

        [Min(0.01f)]
        public float minDistance = 1f;

        [Min(0.1f)]
        public float maxDistance = 25f;

        public AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

        [Header("Effects & Pause")]
        public bool bypassReverbZones = false;
        public bool ignoreListenerPause = false;

        /// <summary>
        /// Devuelve true si existe al menos un AudioClip válido para reproducir.
        /// </summary>
        public bool IsValid
        {
            get
            {
                if (clip != null) return true;
                if (variations != null)
                {
                    for (int i = 0; i < variations.Length; i++)
                    {
                        if (variations[i] != null) return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// Obtiene un clip (elige aleatoriamente entre las variaciones disponibles si existen).
        /// </summary>
        public AudioClip GetClip()
        {
            bool hasVariations = variations != null && variations.Length > 0;
            if (!hasVariations) return clip;

            int totalCount = (clip != null ? 1 : 0) + variations.Length;
            int randomIndex = UnityEngine.Random.Range(0, totalCount);

            if (clip != null)
            {
                if (randomIndex == 0) return clip;
                AudioClip picked = variations[randomIndex - 1];
                if (picked != null) return picked;
            }
            else
            {
                AudioClip picked = variations[randomIndex];
                if (picked != null) return picked;
            }

            // Fallback seguro si alguna entrada del array está vacía
            if (clip != null) return clip;
            for (int i = 0; i < variations.Length; i++)
            {
                if (variations[i] != null) return variations[i];
            }
            return null;
        }

        /// <summary>
        /// Calcula el pitch efectivo aplicando rango aleatorio si corresponde.
        /// </summary>
        public float GetEffectivePitch()
        {
            if (!randomizePitch) return pitch;
            float low = Mathf.Min(minPitch, maxPitch);
            float high = Mathf.Max(minPitch, maxPitch);
            return UnityEngine.Random.Range(low, high);
        }

        /// <summary>
        /// Aplica todos los parámetros de configuración a un AudioSource destino.
        /// </summary>
        public void ApplyTo(AudioSource source, AudioMixerGroup resolvedGroup = null)
        {
            if (source == null) return;

            AudioClip selectedClip = GetClip();
            if (selectedClip != null)
            {
                source.clip = selectedClip;
            }

            source.outputAudioMixerGroup = mixerGroupOverride != null ? mixerGroupOverride : resolvedGroup;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = GetEffectivePitch();
            source.loop = loop;
            source.priority = Mathf.Clamp(priority, 0, 256);
            source.spatialBlend = Mathf.Clamp01(spatialBlend);
            source.minDistance = Mathf.Max(0.01f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.01f, maxDistance);
            source.rolloffMode = rolloffMode;
            source.bypassReverbZones = bypassReverbZones;
            source.ignoreListenerPause = ignoreListenerPause;
        }
    }
}

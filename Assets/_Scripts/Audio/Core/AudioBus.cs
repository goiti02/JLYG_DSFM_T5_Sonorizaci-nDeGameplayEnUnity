using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Canales principales del AudioMixer.
    /// </summary>
    public enum AudioBus
    {
        Master = 0,
        Music = 1,
        Environment = 2,
        FX = 3
    }

    /// <summary>
    /// Constantes de parámetros expuestos en el AudioMixer, claves de PlayerPrefs
    /// y utilidades de conversión lineal <-> decibelios.
    /// </summary>
    public static class AudioMixerParams
    {
        public const string MasterVolumeParam = "MasterVolume";
        public const string MusicVolumeParam = "MusicVolume";
        public const string EnvironmentVolumeParam = "EnvironmentVolume";
        public const string FXVolumeParam = "FXVolume";

        public const string MasterPrefsKey = "Audio_Volume_Master";
        public const string MusicPrefsKey = "Audio_Volume_Music";
        public const string EnvironmentPrefsKey = "Audio_Volume_Environment";
        public const string FXPrefsKey = "Audio_Volume_FX";

        public const float MinLinearVolume = 0.0001f;
        public const float MinDecibels = -80f;
        public const float MaxDecibels = 0f;

        public static string GetExposedParamName(AudioBus bus) => bus switch
        {
            AudioBus.Master => MasterVolumeParam,
            AudioBus.Music => MusicVolumeParam,
            AudioBus.Environment => EnvironmentVolumeParam,
            AudioBus.FX => FXVolumeParam,
            _ => MasterVolumeParam
        };

        public static string GetPrefsKey(AudioBus bus) => bus switch
        {
            AudioBus.Master => MasterPrefsKey,
            AudioBus.Music => MusicPrefsKey,
            AudioBus.Environment => EnvironmentPrefsKey,
            AudioBus.FX => FXPrefsKey,
            _ => MasterPrefsKey
        };

        /// <summary>
        /// Convierte un valor lineal normalizado [0..1] a decibelios [-80..0] mediante Log10 * 20.
        /// </summary>
        public static float LinearToDecibels(float linear01)
        {
            float clamped = Mathf.Clamp(linear01, MinLinearVolume, 1f);
            return Mathf.Log10(clamped) * 20f;
        }

        /// <summary>
        /// Convierte decibelios [-80..0] a escala lineal [0..1].
        /// </summary>
        public static float DecibelsToLinear(float decibels)
        {
            if (decibels <= MinDecibels) return 0f;
            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        }
    }
}

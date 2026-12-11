using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// ScriptableObject que define la música y el sonido ambiente de una zona del mapa
    /// junto con la duración del crossfade y su prioridad en solapamientos.
    /// </summary>
    [CreateAssetMenu(fileName = "Zone_NewProfile", menuName = "Audio/Audio Zone Profile")]
    public class AudioZoneProfile : ScriptableObject
    {
        [Header("Identificación")]
        public string zoneId = "Inicio";

        [Tooltip("Las zonas con mayor prioridad prevalecen cuando hay triggers solapados (ej. Bosque=0, Subzonas=1, Cueva/Pozo=2).")]
        public int priority = 0;

        [Min(0.05f)]
        public float crossfadeDuration = 1.5f;

        [Header("Pistas de Zona (2D / Loop)")]
        public SoundConfig musicTrack = new SoundConfig
        {
            bus = AudioBus.Music,
            loop = true,
            spatialBlend = 0f,
            volume = 0.7f
        };

        public SoundConfig ambientTrack = new SoundConfig
        {
            bus = AudioBus.Environment,
            loop = true,
            spatialBlend = 0f,
            volume = 0.65f
        };
    }
}

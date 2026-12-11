using System;
using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Bus centralizado de eventos de audio y gameplay para mantener el desacoplamiento total
    /// entre jugador, enemigos, recolectables, zonas y sistema de audio.
    /// </summary>
    public static class AudioEventBus
    {
        // Peticiones genéricas de reproducción
        public static event Action<SoundConfig, Vector3> OnPlaySound;
        public static event Action<SoundConfig, AudioSource> OnPlaySoundOnSource;

        // Eventos de gameplay desacoplados
        public static event Action<Vector3, int> OnCollectiblePicked;
        public static event Action<Vector3, int> OnPlayerDamaged;
        public static event Action<Vector3> OnEnemyAttacked;
        public static event Action<Vector3, int> OnEnemyDamaged;
        public static event Action<Vector3> OnEnemyDied;
        public static event Action<string> OnZoneChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnPlaySound = null;
            OnPlaySoundOnSource = null;
            OnCollectiblePicked = null;
            OnPlayerDamaged = null;
            OnEnemyAttacked = null;
            OnEnemyDamaged = null;
            OnEnemyDied = null;
            OnZoneChanged = null;
        }

        public static void RaisePlaySound(SoundConfig config, Vector3 position = default)
        {
            if (config == null || !config.IsValid) return;
            OnPlaySound?.Invoke(config, position);
        }

        public static void RaisePlaySoundOnSource(SoundConfig config, AudioSource targetSource)
        {
            if (config == null || !config.IsValid || targetSource == null) return;
            OnPlaySoundOnSource?.Invoke(config, targetSource);
        }

        public static void RaiseCollectiblePicked(Vector3 position, int amount = 1)
        {
            OnCollectiblePicked?.Invoke(position, amount);
        }

        public static void RaisePlayerDamaged(Vector3 position, int damage = 1)
        {
            OnPlayerDamaged?.Invoke(position, damage);
        }

        public static void RaiseEnemyAttacked(Vector3 position)
        {
            OnEnemyAttacked?.Invoke(position);
        }

        public static void RaiseEnemyDamaged(Vector3 position, int damage = 1)
        {
            OnEnemyDamaged?.Invoke(position, damage);
        }

        public static void RaiseEnemyDied(Vector3 position)
        {
            OnEnemyDied?.Invoke(position);
        }

        public static void RaiseZoneChanged(string zoneId)
        {
            OnZoneChanged?.Invoke(zoneId);
        }
    }
}

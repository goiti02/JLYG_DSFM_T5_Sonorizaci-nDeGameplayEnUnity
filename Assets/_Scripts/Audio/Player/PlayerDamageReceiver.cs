using System;
using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Componente desacoplado en el objeto raíz del jugador que recibe impacto enemigo
    /// a través de IDamageable y notifica al bus de eventos de audio.
    /// </summary>
    public class PlayerDamageReceiver : MonoBehaviour, IDamageable
    {
        [Tooltip("Tiempo mínimo entre notificaciones de daño para evitar repeticiones continuas.")]
        [SerializeField, Min(0f)] private float hurtCooldown = 0.35f;

        public event Action<int> Damaged;

        private float _lastHurtTime = float.NegativeInfinity;

        public void TakeDamage(int amount)
        {
            if (Time.time < _lastHurtTime + hurtCooldown) return;
            _lastHurtTime = Time.time;

            Damaged?.Invoke(amount);
            AudioEventBus.RaisePlayerDamaged(transform.position, amount);
        }
    }
}

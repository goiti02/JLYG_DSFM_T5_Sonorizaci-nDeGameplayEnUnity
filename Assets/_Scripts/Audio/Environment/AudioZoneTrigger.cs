using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Trigger 2D de zona que notifica al AudioZoneManager al entrar o salir el jugador.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class AudioZoneTrigger : MonoBehaviour
    {
        [SerializeField] private AudioZoneProfile zoneProfile;
        [SerializeField] private string playerTag = "Player";

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            if (AudioZoneManager.Instance != null)
            {
                AudioZoneManager.Instance.EnterZone(zoneProfile);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            if (AudioZoneManager.Instance != null)
            {
                AudioZoneManager.Instance.ExitZone(zoneProfile);
            }
        }

        private bool IsPlayer(Collider2D other)
        {
            if (other == null) return false;
            if (!string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag)) return true;
            return other.GetComponentInParent<IPlayerController>() != null;
        }
    }
}

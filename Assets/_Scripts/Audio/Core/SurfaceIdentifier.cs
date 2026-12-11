using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Componente opcional para etiquetar explícitamente un collider o plataforma
    /// con un SurfaceAudioData concreto.
    /// </summary>
    public class SurfaceIdentifier : MonoBehaviour
    {
        [SerializeField] private SurfaceAudioData surfaceData;

        public SurfaceAudioData SurfaceData => surfaceData;
    }
}

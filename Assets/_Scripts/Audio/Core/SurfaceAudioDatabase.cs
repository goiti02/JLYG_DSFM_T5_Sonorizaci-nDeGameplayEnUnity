using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AudioSystem
{
    /// <summary>
    /// Base de datos central de superficies que resuelve qué SurfaceAudioData corresponde
    /// a un impacto de suelo 2D (por SurfaceIdentifier, Tilemap sprite, SpriteRenderer, PhysicsMaterial2D o Tag).
    /// </summary>
    [CreateAssetMenu(fileName = "SurfaceAudioDatabase", menuName = "Audio/Surface Audio Database")]
    public class SurfaceAudioDatabase : ScriptableObject
    {
        [Tooltip("Listado de superficies registradas en orden de evaluación.")]
        public List<SurfaceAudioData> surfaces = new List<SurfaceAudioData>();

        [Tooltip("Superficie de respaldo cuando ninguna regla coincide.")]
        public SurfaceAudioData defaultSurface;

        /// <summary>
        /// Resuelve la superficie de audio a partir de un RaycastHit2D en el suelo.
        /// Prioridad: SurfaceIdentifier -> Sprite del Tilemap -> SpriteRenderer -> PhysicsMaterial2D -> Tag -> Default.
        /// </summary>
        public SurfaceAudioData ResolveSurface(RaycastHit2D hit)
        {
            if (hit.collider == null) return defaultSurface;

            // 1. Override explícito mediante componente SurfaceIdentifier
            if (hit.collider.TryGetComponent(out SurfaceIdentifier identifier) && identifier.SurfaceData != null)
            {
                return identifier.SurfaceData;
            }

            // 2. Sprite del Tilemap en el punto de contacto
            if (hit.collider.TryGetComponent(out Tilemap tilemap))
            {
                Vector3 sampleWorldPos = hit.point - hit.normal * 0.05f;
                Vector3Int cellPos = tilemap.WorldToCell(sampleWorldPos);
                Sprite tileSprite = tilemap.GetSprite(cellPos);
                SurfaceAudioData byTileSprite = FindBySprite(tileSprite);
                if (byTileSprite != null) return byTileSprite;
            }

            // 3. SpriteRenderer del collider impactado o sus hijos (ej. plataformas compuestas)
            SpriteRenderer spriteRenderer = hit.collider.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = hit.collider.GetComponentInChildren<SpriteRenderer>();
            }
            if (spriteRenderer != null)
            {
                SurfaceAudioData bySprite = FindBySprite(spriteRenderer.sprite);
                if (bySprite != null) return bySprite;
            }

            // 4. PhysicsMaterial2D
            PhysicsMaterial2D sharedMat = hit.collider.sharedMaterial;
            if (sharedMat != null)
            {
                for (int i = 0; i < surfaces.Count; i++)
                {
                    if (surfaces[i] != null && surfaces[i].MatchesMaterial(sharedMat))
                        return surfaces[i];
                }
            }

            // 5. Tag del GameObject
            string objTag = hit.collider.tag;
            if (!string.IsNullOrEmpty(objTag) && objTag != "Untagged")
            {
                for (int i = 0; i < surfaces.Count; i++)
                {
                    if (surfaces[i] != null && surfaces[i].MatchesTag(objTag))
                        return surfaces[i];
                }
            }

            return defaultSurface;
        }

        private SurfaceAudioData FindBySprite(Sprite sprite)
        {
            if (sprite == null) return null;
            for (int i = 0; i < surfaces.Count; i++)
            {
                if (surfaces[i] != null && surfaces[i].MatchesSprite(sprite))
                    return surfaces[i];
            }
            return null;
        }
    }
}

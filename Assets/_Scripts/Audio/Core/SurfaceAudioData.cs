using System;
using System.Collections.Generic;
using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// ScriptableObject que representa un tipo de superficie (hierba, piedra, madera, barro, etc.)
    /// y mapea sus tags, PhysicsMaterial2D y sprites/tiles asociados con sus sonidos de pisadas/aterrizaje.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSurfaceAudioData", menuName = "Audio/Surface Audio Data")]
    public class SurfaceAudioData : ScriptableObject
    {
        [Header("Identificación de superficie")]
        public string surfaceName = "Default";

        [Tooltip("Tags de GameObject asociados a esta superficie.")]
        public string[] tags;

        [Tooltip("Materiales físicos 2D asociados a esta superficie.")]
        public PhysicsMaterial2D[] physicsMaterials;

        [Tooltip("Sprites de Tilemap o SpriteRenderer asociados a esta superficie.")]
        public Sprite[] surfaceSprites;

        [Header("Sonidos")]
        [Tooltip("Lista de variaciones de SoundConfig para los pasos sobre esta superficie.")]
        public List<SoundConfig> footstepSounds = new List<SoundConfig>();

        [Tooltip("Sonido opcional al aterrizar sobre esta superficie.")]
        public SoundConfig landSound;

        public bool MatchesTag(string candidateTag)
        {
            if (string.IsNullOrEmpty(candidateTag) || tags == null) return false;
            for (int i = 0; i < tags.Length; i++)
            {
                if (!string.IsNullOrEmpty(tags[i]) && string.Equals(tags[i], candidateTag, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public bool MatchesMaterial(PhysicsMaterial2D material)
        {
            if (material == null || physicsMaterials == null) return false;
            for (int i = 0; i < physicsMaterials.Length; i++)
            {
                if (physicsMaterials[i] == material) return true;
            }
            return false;
        }

        public bool MatchesSprite(Sprite sprite)
        {
            if (sprite == null || surfaceSprites == null) return false;
            for (int i = 0; i < surfaceSprites.Length; i++)
            {
                if (surfaceSprites[i] == sprite) return true;
            }
            return false;
        }

        public SoundConfig GetRandomFootstep()
        {
            if (footstepSounds == null || footstepSounds.Count == 0) return null;

            // Filtra en caliente sin asignaciones extra intentando elegir una entrada válida
            int start = UnityEngine.Random.Range(0, footstepSounds.Count);
            for (int offset = 0; offset < footstepSounds.Count; offset++)
            {
                SoundConfig candidate = footstepSounds[(start + offset) % footstepSounds.Count];
                if (candidate != null && candidate.IsValid)
                    return candidate;
            }
            return null;
        }
    }
}

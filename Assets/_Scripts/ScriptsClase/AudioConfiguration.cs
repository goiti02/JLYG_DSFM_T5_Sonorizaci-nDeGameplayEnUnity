using System;
using System.Collections.Generic;
using UnityEngine;

public class AudioConfiguration : MonoBehaviour
{
    public List<AudioClip> lista;

    void Awake()
    {
        // Borrador de clase incompleto; comentado temporalmente para que compile el proyecto.
        // La arquitectura modular de audio está en Assets/_Scripts/Audio/Core/.
        /*
        for (int i = 0; i < JointLimitState2D.Count; i++)
        {
            diccionario.Add(lista[i].id, lista[i].audio);
        }
        PlayClip("power");
        */
    }
}

[Serializable]
public struct AudioClipParams
{
    public AudioClip clip;
    [Range(0, 1)] public float volume;
    [Min(0)] public float randomRangePitch;
}

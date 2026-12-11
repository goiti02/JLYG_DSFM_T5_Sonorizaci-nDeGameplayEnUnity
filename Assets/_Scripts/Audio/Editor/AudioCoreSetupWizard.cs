#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem.Editor
{
    /// <summary>
    /// Utilidad de Editor para generar el AudioMixer principal (Master/Music/Environment/FX
    /// con sus parámetros expuestos), la SurfaceAudioDatabase inicial y el GameObject AudioManager.
    /// </summary>
    public static class AudioCoreSetupWizard
    {
        private const string MixerAssetPath = "Assets/Audio/MainAudioMixer.mixer";
        private const string SurfacesFolderPath = "Assets/Audio/Surfaces";
        private const string SurfaceDbPath = "Assets/Audio/Surfaces/SurfaceAudioDatabase.asset";
        private const string DefaultSurfacePath = "Assets/Audio/Surfaces/Surface_Default.asset";

        [MenuItem("Tools/Audio/Setup Core Architecture (Mixer + SurfaceDB + Manager)")]
        public static void SetupCoreArchitecture()
        {
            EnsureFolders();
            AudioMixer mixer = CreateOrLoadMainAudioMixer();
            SurfaceAudioDatabase db = CreateOrLoadSurfaceDatabase();
            SetupAudioManagerInScene(mixer);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AudioCoreSetupWizard] Arquitectura core lista: MainAudioMixer, SurfaceAudioDatabase y AudioManager configurados.");
            if (mixer != null) Selection.activeObject = mixer;
            else if (db != null) Selection.activeObject = db;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Audio",
                "Assets/Audio/Player",
                "Assets/Audio/Enemies",
                "Assets/Audio/Collectibles",
                "Assets/Audio/Environment",
                "Assets/Audio/Music",
                "Assets/Audio/UI",
                SurfacesFolderPath
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder)?.Replace("\\", "/");
                    string name = Path.GetFileName(folder);
                    if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                    {
                        AssetDatabase.CreateFolder(parent, name);
                    }
                }
            }
        }

        private static AudioMixer CreateOrLoadMainAudioMixer()
        {
            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (existing != null)
            {
                Debug.Log($"[AudioCoreSetupWizard] AudioMixer ya existente en {MixerAssetPath}.");
                return existing;
            }

            Assembly editorAsm = typeof(UnityEditor.Editor).Assembly;
            Type mixerControllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
            Type groupControllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type exposedParamType = editorAsm.GetType("UnityEditor.Audio.ExposedAudioParameter");
            Type groupParamPathType = editorAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");

            if (mixerControllerType == null || groupControllerType == null)
            {
                Debug.LogError("[AudioCoreSetupWizard] No se pudo localizar AudioMixerController interno. Crea Assets/Audio/MainAudioMixer.mixer manualmente.");
                return null;
            }

            MethodInfo createAtPath = mixerControllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (createAtPath == null)
            {
                Debug.LogError("[AudioCoreSetupWizard] No se encontró CreateMixerControllerAtPath.");
                return null;
            }

            object mixerCtrl = createAtPath.Invoke(null, new object[] { MixerAssetPath });
            if (mixerCtrl == null)
            {
                Debug.LogError("[AudioCoreSetupWizard] Error al crear MainAudioMixer.");
                return null;
            }

            PropertyInfo masterGroupProp = mixerControllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object masterGroup = masterGroupProp?.GetValue(mixerCtrl);

            MethodInfo createNewGroup = mixerControllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo addChildToParent = mixerControllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo sanitizeViews = mixerControllerType.GetMethod("SanitizeGroupViews", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo addToView = mixerControllerType.GetMethod("AddGroupToCurrentView", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo viewsProp = mixerControllerType.GetProperty("views", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            sanitizeViews?.Invoke(mixerCtrl, null);

            object musicGroup = createNewGroup?.Invoke(mixerCtrl, new object[] { "Music", false });
            object envGroup = createNewGroup?.Invoke(mixerCtrl, new object[] { "Environment", false });
            object fxGroup = createNewGroup?.Invoke(mixerCtrl, new object[] { "FX", false });

            if (masterGroup != null && addChildToParent != null)
            {
                foreach (object g in new[] { musicGroup, envGroup, fxGroup })
                {
                    if (g == null) continue;
                    addChildToParent.Invoke(mixerCtrl, new[] { g, masterGroup });
                    Array views = viewsProp?.GetValue(mixerCtrl) as Array;
                    if (views != null && views.Length > 0)
                    {
                        addToView?.Invoke(mixerCtrl, new[] { g });
                    }
                }
            }

            // Exponer parámetros de volumen: MasterVolume, MusicVolume, EnvironmentVolume, FXVolume
            TryExposeGroupVolume(mixerCtrl, mixerControllerType, groupControllerType, exposedParamType, groupParamPathType, masterGroup, AudioMixerParams.MasterVolumeParam);
            TryExposeGroupVolume(mixerCtrl, mixerControllerType, groupControllerType, exposedParamType, groupParamPathType, musicGroup, AudioMixerParams.MusicVolumeParam);
            TryExposeGroupVolume(mixerCtrl, mixerControllerType, groupControllerType, exposedParamType, groupParamPathType, envGroup, AudioMixerParams.EnvironmentVolumeParam);
            TryExposeGroupVolume(mixerCtrl, mixerControllerType, groupControllerType, exposedParamType, groupParamPathType, fxGroup, AudioMixerParams.FXVolumeParam);

            EditorUtility.SetDirty((UnityEngine.Object)mixerCtrl);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
        }

        private static void TryExposeGroupVolume(
            object mixerCtrl,
            Type mixerControllerType,
            Type groupControllerType,
            Type exposedParamType,
            Type groupParamPathType,
            object groupObj,
            string exposedName)
        {
            if (groupObj == null || exposedParamType == null) return;

            try
            {
                MethodInfo getGuidForVolume = groupControllerType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (getGuidForVolume == null) return;

                ParameterInfo[] sigParams = getGuidForVolume.GetParameters();
                object[] invokeArgs;
                if (sigParams.Length == 0)
                {
                    invokeArgs = null;
                }
                else if (sigParams.Length == 1)
                {
                    PropertyInfo targetSnapshotProp = mixerControllerType.GetProperty("TargetSnapshot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    object snapshot = targetSnapshotProp?.GetValue(mixerCtrl);
                    if (snapshot == null) return;
                    invokeArgs = new[] { snapshot };
                }
                else
                {
                    return;
                }

                object volumeGuidObj = getGuidForVolume.Invoke(groupObj, invokeArgs);
                if (!(volumeGuidObj is GUID volumeGuid)) return;

                object exposedParam = Activator.CreateInstance(exposedParamType);
                FieldInfo nameField = exposedParamType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo guidField = exposedParamType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                nameField?.SetValue(exposedParam, exposedName);
                guidField?.SetValue(exposedParam, volumeGuid);

                PropertyInfo exposedParamsProp = mixerControllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (exposedParamsProp == null) return;

                Array current = exposedParamsProp.GetValue(mixerCtrl) as Array;
                int currentLen = current?.Length ?? 0;
                Array next = Array.CreateInstance(exposedParamType, currentLen + 1);
                if (current != null) Array.Copy(current, next, currentLen);
                next.SetValue(exposedParam, currentLen);
                exposedParamsProp.SetValue(mixerCtrl, next);

                _ = groupParamPathType;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AudioCoreSetupWizard] No se pudo exponer automáticamente '{exposedName}'. Puedes exponerlo manualmente en el AudioMixer (clic derecho en Volume -> Expose). Detalle: {ex.Message}");
            }
        }

        private static SurfaceAudioDatabase CreateOrLoadSurfaceDatabase()
        {
            SurfaceAudioData defaultSurface = AssetDatabase.LoadAssetAtPath<SurfaceAudioData>(DefaultSurfacePath);
            if (defaultSurface == null)
            {
                defaultSurface = ScriptableObject.CreateInstance<SurfaceAudioData>();
                defaultSurface.surfaceName = "Default";
                AssetDatabase.CreateAsset(defaultSurface, DefaultSurfacePath);
            }

            SurfaceAudioDatabase db = AssetDatabase.LoadAssetAtPath<SurfaceAudioDatabase>(SurfaceDbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<SurfaceAudioDatabase>();
                db.defaultSurface = defaultSurface;
                db.surfaces = new List<SurfaceAudioData> { defaultSurface };
                AssetDatabase.CreateAsset(db, SurfaceDbPath);
            }

            EditorUtility.SetDirty(defaultSurface);
            EditorUtility.SetDirty(db);
            return db;
        }

        private static void SetupAudioManagerInScene(AudioMixer mixer)
        {
            AudioManager manager = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            if (manager == null)
            {
                GameObject go = new GameObject("AudioManager");
                Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
                manager = go.AddComponent<AudioManager>();
            }

            if (mixer == null) return;

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("mainMixer").objectReferenceValue = mixer;

            AudioMixerGroup[] masterMatches = mixer.FindMatchingGroups("Master");
            AudioMixerGroup[] musicMatches = mixer.FindMatchingGroups("Music");
            AudioMixerGroup[] envMatches = mixer.FindMatchingGroups("Environment");
            AudioMixerGroup[] fxMatches = mixer.FindMatchingGroups("FX");

            if (masterMatches.Length > 0) so.FindProperty("masterGroup").objectReferenceValue = masterMatches[0];
            if (musicMatches.Length > 0) so.FindProperty("musicGroup").objectReferenceValue = musicMatches[0];
            if (envMatches.Length > 0) so.FindProperty("environmentGroup").objectReferenceValue = envMatches[0];
            if (fxMatches.Length > 0) so.FindProperty("fxGroup").objectReferenceValue = fxMatches[0];

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(manager);
        }
    }
}
#endif

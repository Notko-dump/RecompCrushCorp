#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RecompCrushCorp.Editor
{
    /// <summary>
    /// Applies lightweight texture/audio compression presets and validates
    /// materials, shaders, characters, and environment assets inside Unity Editor.
    /// </summary>
    public static class CrushUnityOptimizer
    {
        private const int LinuxMaxTextureSize = 2048;
        private const int AndroidMaxTextureSize = 1024;
        private const float VorbisQuality = 0.6f;
        private const double StreamingAudioThresholdSeconds = 5.0;
        private const string ErrorShaderName = "Hidden/InternalErrorShader";
        private const string DummyShaderPrefix = "Hidden/";

        public sealed record ValidationSummary(
            int MaterialCount,
            int BrokenMaterialCount,
            int DummyShaderCount,
            int AnimatorCount,
            int SceneCount);

        [MenuItem("RecompCrushCorp/Optimize Assets (Linux + Android)")]
        public static void ApplyLightweightOptimization()
        {
            OptimizeTextures();
            OptimizeAudioClips();
            AssetDatabase.SaveAssets();
            Debug.Log("[RecompCrushCorp] Texture and audio optimization pass complete.");
        }

        public static ValidationSummary ValidateProjectAssets()
        {
            string[] materialGuids = AssetDatabase.FindAssets("t:Material");
            int brokenMaterials = 0;
            int dummyShaders = 0;

            foreach (string guid in materialGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null)
                {
                    brokenMaterials++;
                    Debug.LogError($"[RecompCrushCorp] Missing material/shader at {path}");
                    continue;
                }

                if (string.Equals(mat.shader.name, ErrorShaderName, StringComparison.Ordinal))
                {
                    brokenMaterials++;
                    Debug.LogError($"[RecompCrushCorp] InternalErrorShader on material {path}");
                }
                else if (mat.shader.name.StartsWith(DummyShaderPrefix, StringComparison.Ordinal) &&
                         !mat.shader.name.Contains("lilToon", StringComparison.OrdinalIgnoreCase) &&
                         !mat.shader.name.Contains("VFX", StringComparison.OrdinalIgnoreCase))
                {
                    dummyShaders++;
                    Debug.LogWarning($"[RecompCrushCorp] Hidden/dummy shader '{mat.shader.name}' on {path}");
                }
            }

            string[] animatorGuids = AssetDatabase.FindAssets("t:RuntimeAnimatorController");
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");

            var summary = new ValidationSummary(
                MaterialCount: materialGuids.Length,
                BrokenMaterialCount: brokenMaterials,
                DummyShaderCount: dummyShaders,
                AnimatorCount: animatorGuids.Length,
                SceneCount: sceneGuids.Length);

            Debug.Log(
                $"[RecompCrushCorp] Validation: materials={summary.MaterialCount}, " +
                $"broken={summary.BrokenMaterialCount}, dummyShaders={summary.DummyShaderCount}, " +
                $"animators={summary.AnimatorCount}, scenes={summary.SceneCount}");

            return summary;
        }

        private static void OptimizeTextures()
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D");
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    continue;
                }

                bool changed = false;
                if (!importer.streamingMipmaps)
                {
                    importer.streamingMipmaps = true;
                    changed = true;
                }

                TextureImporterPlatformSettings linuxSettings = importer.GetPlatformTextureSettings("Standalone");
                if (!linuxSettings.overridden || linuxSettings.maxTextureSize > LinuxMaxTextureSize)
                {
                    linuxSettings.name = "Standalone";
                    linuxSettings.overridden = true;
                    linuxSettings.maxTextureSize = LinuxMaxTextureSize;
                    linuxSettings.textureCompression = TextureImporterCompression.CompressedHQ;
                    linuxSettings.crunchedCompression = true;
                    importer.SetPlatformTextureSettings(linuxSettings);
                    changed = true;
                }

                TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
                if (!androidSettings.overridden || androidSettings.maxTextureSize > AndroidMaxTextureSize)
                {
                    androidSettings.name = "Android";
                    androidSettings.overridden = true;
                    androidSettings.maxTextureSize = AndroidMaxTextureSize;
                    androidSettings.format = TextureImporterFormat.ASTC_6x6;
                    androidSettings.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(androidSettings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void OptimizeAudioClips()
        {
            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip");
            foreach (string guid in audioGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                {
                    continue;
                }

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                AudioClipLoadType targetLoadType = clip != null && clip.length > StreamingAudioThresholdSeconds
                    ? AudioClipLoadType.Streaming
                    : AudioClipLoadType.CompressedInMemory;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                    Math.Abs(settings.quality - VorbisQuality) > 0.01f ||
                    settings.loadType != targetLoadType)
                {
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = VorbisQuality;
                    settings.loadType = targetLoadType;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
#endif

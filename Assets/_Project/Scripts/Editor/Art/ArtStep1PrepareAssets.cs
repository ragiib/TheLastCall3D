#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep1PrepareAssets
    {
        public const string ModelsRoot = "Assets/_Project/Art/Models";

        [MenuItem("TheLastCall/Art/1 Prepare Assets")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            Directory.CreateDirectory(ArtFallbackTextures.TexturesRoot);
            Directory.CreateDirectory(ModelsRoot);

            int fallbackCount = ArtFallbackTextures.GenerateAll(onlyMissing: true);

            // Enforce 1024 max size & compression on every texture under Art/Textures
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFallbackTextures.TexturesRoot });
            long totalDiskBytes = 0;

            for (int i = 0; i < texGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                if (File.Exists(path))
                {
                    totalDiskBytes += new FileInfo(path).Length;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && (importer.maxTextureSize > 1024 || importer.textureCompression == TextureImporterCompression.Uncompressed))
                {
                    importer.maxTextureSize = 1024;
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    importer.SaveAndReimport();
                }
            }

            // Audit optional CC0 models under Art/Models
            string[] modelGuids = AssetDatabase.FindAssets("t:GameObject", new[] { ModelsRoot });
            int modelCount = 0;
            for (int i = 0; i < modelGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
                if (path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase))
                {
                    modelCount++;
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    int tris = CountTriangles(model);
                    if (tris > 15000)
                    {
                        Debug.LogWarning($"[Art Step 1] Model '{path}' has {tris} triangles (over 15k budget).");
                    }
                }
            }

            AssetDatabase.Refresh();
            float mb = totalDiskBytes / (1024.0f * 1024.0f);
            Debug.Log(
                $"[Art Step 1] Complete: {texGuids.Length} textures ({mb:0.2} MB on disk), " +
                $"{fallbackCount} fallback set(s) generated, {modelCount} imported model(s) found. " +
                $"See Assets/_Project/Art/DOWNLOADS_TODO.md to drop in Poly Haven / ambientCG CC0 assets.");
        }

        private static int CountTriangles(GameObject go)
        {
            if (go == null) return 0;
            int total = 0;
            MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null)
                {
                    total += filters[i].sharedMesh.triangles.Length / 3;
                }
            }
            return total;
        }
    }
}
#endif

#if UNITY_EDITOR
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep6BakeLighting
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";

        [MenuItem("TheLastCall/Art/6 Bake Lighting")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError($"[Art Step 6] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Stopwatch sw = Stopwatch.StartNew();

            bool ok = Lightmapping.Bake();
            sw.Stop();

            if (ok)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                int lightmapCount = LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : 0;
                Debug.Log($"[Art Step 6] Lighting bake succeeded in {sw.Elapsed.TotalSeconds:0.1}s ({lightmapCount} lightmap atlas(es)).");
            }
            else
            {
                Debug.LogError(
                    $"[Art Step 6] Lighting bake failed after {sw.Elapsed.TotalSeconds:0.1}s. " +
                    $"Settings: lightmapper={LightmapEditorSettings.lightmapper}, " +
                    $"resolution={LightmapEditorSettings.bakeResolution}, " +
                    $"maxAtlas={LightmapEditorSettings.maxAtlasSize}, " +
                    $"bakedGI={Lightmapping.bakedGI}.");
            }
        }
    }
}
#endif

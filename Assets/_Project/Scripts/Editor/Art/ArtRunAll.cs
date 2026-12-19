#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtRunAll
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";

        [MenuItem("TheLastCall/Art/Run Steps 1 to 5 and 7")]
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

            ArtStep1PrepareAssets.Run();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError($"[Art RunAll] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ArtStep2MaterialsAndUVs.ApplyToOpenScene(scene);
            ArtStep3ArchitecturalDetail.BuildDetail(scene);
            ArtStep4ReplaceProps.ReplacePropsInScene(scene);
            ArtStep5LightingSetup.SetupLighting(scene);
            ArtStep7EffectsAndPost.ApplyEffectsAndPost(scene);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            int totalTris = CountSceneTriangles(scene);
            int lightCount = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            Debug.Log($"[Art RunAll] Complete! Scene triangles: {totalTris}, total lights: {lightCount}. Run 'TheLastCall/Art/6 Bake Lighting' when ready.");
        }

        private static int CountSceneTriangles(Scene scene)
        {
            int total = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                MeshFilter[] filters = roots[r].GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh != null)
                    {
                        total += filters[i].sharedMesh.triangles.Length / 3;
                    }
                }
            }
            return total;
        }
    }
}
#endif

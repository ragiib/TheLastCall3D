#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep5LightingSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string RootName = "Art_Lighting";

        [MenuItem("TheLastCall/Art/5 Lighting Setup")]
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
                Debug.LogError($"[Art Step 5] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SetupLighting(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void SetupLighting(Scene scene)
        {
            // Clean up previous Art_Lighting root
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }

            // 1. Mark static architecture ContributeGI | BatchingStatic | OccluderStatic
            int staticCount = MarkStaticArchitecture(scene);

            // 2. Lightmap settings (progressive CPU, medium quality, 20 texels/unit, max 1024, AO on)
            LightmapEditorSettings.lightmapper = LightmapEditorSettings.Lightmapper.ProgressiveCPU;
            LightmapEditorSettings.bakeResolution = 20.0f;
            LightmapEditorSettings.maxAtlasSize = 1024;
            LightmapEditorSettings.enableAmbientOcclusion = true;
            LightmapEditorSettings.aoMaxDistance = 1.2f;
            LightmapEditorSettings.filteringMode = LightmapEditorSettings.FilterMode.Auto;
            LightmapEditorSettings.textureCompression = true;
            Lightmapping.realtimeGI = false;
            Lightmapping.bakedGI = true;

            // 3. Moonlight -> Mixed so it contributes to baked indirect bounce
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    lights[i].lightmapBakeType = LightmapBakeType.Mixed;
                }
            }

            GameObject root = new GameObject(RootName);

            // 4. Baked-only warm fill lights next to room lights
            CreateBakedFill(root.transform, "Art_FillLight_Porch", new Vector3(-1.0f, 2.55f, -1.6f), 8.0f, 1.4f, new Color(1.0f, 0.80f, 0.54f));
            CreateBakedFill(root.transform, "Art_FillLight_Hall", new Vector3(-1.0f, 2.55f, 2.4f), 9.0f, 1.2f, new Color(1.0f, 0.78f, 0.52f));
            CreateBakedFill(root.transform, "Art_FillLight_Living", new Vector3(-2.5f, 2.45f, 8.2f), 9.5f, 1.2f, new Color(1.0f, 0.76f, 0.50f));
            CreateBakedFill(root.transform, "Art_FillLight_Landing", new Vector3(-4.0f, 5.65f, 7.8f), 9.0f, 1.2f, new Color(1.0f, 0.80f, 0.55f));

            // Dim cool baked bounce lights at windows
            Color coolBounce = new Color(0.45f, 0.58f, 0.82f);
            CreateBakedFill(root.transform, "Art_FillLight_Win_LivN", new Vector3(-3.0f, 1.5f, 10.4f), 6.0f, 0.85f, coolBounce);
            CreateBakedFill(root.transform, "Art_FillLight_Win_LivW", new Vector3(-5.4f, 1.5f, 8.2f), 6.0f, 0.85f, coolBounce);
            CreateBakedFill(root.transform, "Art_FillLight_Win_KitE", new Vector3(5.4f, 1.5f, 8.2f), 5.5f, 0.65f, coolBounce);

            // 5. Light Probe Groups (ground floor & first floor, ~2 m spacing)
            CreateLightProbeGrid(root.transform, "Art_LightProbes_Ground", new Vector3(-5.0f, 0.8f, 1.0f), new Vector3(5.0f, 2.4f, 10.0f), 2.5f);
            CreateLightProbeGrid(root.transform, "Art_LightProbes_First", new Vector3(-5.0f, 4.0f, 1.5f), new Vector3(5.0f, 5.4f, 10.0f), 2.5f);

            // 6. Reflection Probes (box projection, res 128, Baked)
            CreateReflectionProbe(root.transform, "Art_ReflectionProbe_Hall", new Vector3(-1.0f, 1.5f, 2.75f), new Vector3(6.0f, 3.2f, 5.6f));
            CreateReflectionProbe(root.transform, "Art_ReflectionProbe_Living", new Vector3(-2.75f, 1.5f, 8.25f), new Vector3(6.6f, 3.2f, 5.6f));
            CreateReflectionProbe(root.transform, "Art_ReflectionProbe_Kitchen", new Vector3(3.25f, 1.5f, 8.25f), new Vector3(5.6f, 3.2f, 5.6f));
            CreateReflectionProbe(root.transform, "Art_ReflectionProbe_Landing", new Vector3(-3.8f, 4.7f, 8.25f), new Vector3(4.5f, 3.2f, 5.6f));

            Debug.Log($"[Art Step 5] Complete: {staticCount} static objects marked, baked fill lights + 2 LightProbeGroups + 4 ReflectionProbes placed.");
        }

        private static int MarkStaticArchitecture(Scene scene)
        {
            StaticEditorFlags flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic;
            int count = 0;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                string rootName = roots[r].name;
                if (rootName.StartsWith("Player") || rootName.StartsWith("Entity_") ||
                    rootName.StartsWith("Hide_") || rootName.StartsWith("Systems") ||
                    rootName.StartsWith("House_Systems") || rootName.StartsWith("Final_Systems") ||
                    rootName.StartsWith("Waypoint_") || rootName.StartsWith("Checkpoint_") ||
                    rootName.StartsWith("Final_Phone"))
                {
                    continue;
                }

                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    GameObject go = all[i].gameObject;
                    if (ShouldSkipStatic(go))
                    {
                        continue;
                    }

                    if (go.GetComponent<MeshRenderer>() != null)
                    {
                        GameObjectUtility.SetStaticEditorFlags(go, flags);
                        count++;
                    }
                }
            }

            return count;
        }

        private static bool ShouldSkipStatic(GameObject go)
        {
            string n = go.name;
            if (n.Contains("Door") || n.Contains("Drawer") || n.Contains("Pickup") ||
                n.Contains("Note") || n.Contains("Photo") || n.Contains("Phone") ||
                n.Contains("Entity") || n.Contains("Clock") || n.StartsWith("Art_Rain") ||
                n.StartsWith("Art_Dust") || n.StartsWith("Art_MoonShaft") || n.StartsWith("Art_WindowGlass"))
            {
                return true;
            }

            Transform p = go.transform.parent;
            while (p != null)
            {
                if (p.name.Contains("Door") || p.name.Contains("Drawer") || p.name.StartsWith("Hide_") ||
                    p.name.StartsWith("PhotoFrame_") || p.name == "House_Clock_Frozen")
                {
                    return true;
                }
                p = p.parent;
            }

            return false;
        }

        private static void CreateBakedFill(Transform parent, string name, Vector3 pos, float range, float intensity, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void CreateLightProbeGrid(Transform parent, string name, Vector3 min, Vector3 max, float spacing)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LightProbeGroup group = go.AddComponent<LightProbeGroup>();

            var positions = new System.Collections.Generic.List<Vector3>();
            for (float x = min.x; x <= max.x + 0.01f; x += spacing)
            {
                for (float y = min.y; y <= max.y + 0.01f; y += 1.4f)
                {
                    for (float z = min.z; z <= max.z + 0.01f; z += spacing)
                    {
                        positions.Add(new Vector3(x, y, z));
                    }
                }
            }

            group.probePositions = positions.ToArray();
        }

        private static void CreateReflectionProbe(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = size;
            probe.intensity = 0.75f;
        }
    }
}
#endif

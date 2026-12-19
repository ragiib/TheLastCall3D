#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep4ReplaceProps
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string ModelsRoot = "Assets/_Project/Art/Models";

        private static readonly string[] TargetPropNames =
        {
            "Living_Sofa_Seat",
            "Living_TableTop",
            "Living_Chair_A",
            "Living_Chair_B",
            "Bedroom_A_Bed",
            "Bedroom_B_Bed",
            "Final_BedsideTable",
            "Final_BedroomB_Desk",
            "Cabinet_Body",
            "Hide_Wardrobe_LivingRoom",
            "Hide_Pantry_Kitchen",
            "Hide_UnderStairs_Hall"
        };

        private static readonly Dictionary<string, string[]> Keywords = new Dictionary<string, string[]>
        {
            ["Living_Sofa_Seat"] = new[] { "sofa", "couch" },
            ["Living_TableTop"] = new[] { "dining", "table" },
            ["Living_Chair_A"] = new[] { "chair" },
            ["Living_Chair_B"] = new[] { "chair" },
            ["Bedroom_A_Bed"] = new[] { "bed" },
            ["Bedroom_B_Bed"] = new[] { "bed" },
            ["Final_BedsideTable"] = new[] { "bedside", "nightstand" },
            ["Final_BedroomB_Desk"] = new[] { "desk", "table" },
            ["Cabinet_Body"] = new[] { "cabinet", "drawer" },
            ["Hide_Wardrobe_LivingRoom"] = new[] { "wardrobe" },
            ["Hide_Pantry_Kitchen"] = new[] { "cupboard", "cabinet" },
            ["Hide_UnderStairs_Hall"] = new[] { "cupboard", "wardrobe" }
        };

        [MenuItem("TheLastCall/Art/4 Replace Props")]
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
                Debug.LogError($"[Art Step 4] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ReplacePropsInScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void ReplacePropsInScene(Scene scene)
        {
            List<string> modelPaths = CollectModelPaths();
            int replaced = 0;
            int keptPrimitive = 0;

            for (int i = 0; i < TargetPropNames.Length; i++)
            {
                string propName = TargetPropNames[i];
                GameObject prop = FindInScene(scene, propName);
                if (prop == null)
                {
                    continue;
                }

                // Remove any previous Art_*_Model child so this step is idempotent
                Transform oldModel = prop.transform.Find($"Art_{propName}_Model");
                if (oldModel != null)
                {
                    UnityEngine.Object.DestroyImmediate(oldModel.gameObject);
                }

                string matchedPath = FindMatchingModel(propName, modelPaths);
                if (string.IsNullOrEmpty(matchedPath))
                {
                    keptPrimitive++;
                    Debug.Log($"[Art Step 4] Kept primitive for '{propName}' (no matching model in '{ModelsRoot}').");
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(matchedPath);
                if (prefab == null)
                {
                    keptPrimitive++;
                    continue;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = $"Art_{propName}_Model";
                instance.transform.SetParent(prop.transform, false);

                // Strip colliders so original primitive colliders & scripts stay authoritative
                Collider[] cols = instance.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++)
                {
                    UnityEngine.Object.DestroyImmediate(cols[c]);
                }

                ConvertNonURPMaterials(instance);
                FitModelToTargetBounds(instance, prop);

                Renderer primRenderer = prop.GetComponent<Renderer>();
                if (primRenderer != null)
                {
                    primRenderer.enabled = false;
                }

                replaced++;
                Debug.Log($"[Art Step 4] Replaced '{propName}' visual with '{matchedPath}'.");
            }

            Debug.Log($"[Art Step 4] Complete: {replaced} prop(s) replaced with models, {keptPrimitive} kept as PBR-textured primitives.");
        }

        private static List<string> CollectModelPaths()
        {
            List<string> results = new List<string>();
            if (!AssetDatabase.IsValidFolder(ModelsRoot))
            {
                return results;
            }

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { ModelsRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".obj", StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(path);
                }
            }

            return results;
        }

        private static string FindMatchingModel(string propName, List<string> modelPaths)
        {
            if (!Keywords.TryGetValue(propName, out string[] keys))
            {
                return null;
            }

            for (int p = 0; p < modelPaths.Count; p++)
            {
                string lower = modelPaths[p].ToLowerInvariant();
                for (int k = 0; k < keys.Length; k++)
                {
                    if (lower.Contains(keys[k]))
                    {
                        return modelPaths[p];
                    }
                }
            }

            return null;
        }

        private static void ConvertNonURPMaterials(GameObject instance)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || mat.shader == null) continue;
                    if (!mat.shader.name.StartsWith("Universal Render Pipeline/"))
                    {
                        Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.gray;
                        Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                        Material converted = new Material(urpLit) { name = mat.name + "_URP" };
                        converted.SetColor("_BaseColor", col);
                        if (mainTex != null) converted.SetTexture("_BaseMap", mainTex);
                        converted.SetFloat("_Smoothness", 0.2f);
                        mats[m] = converted;
                    }
                }
                renderers[i].sharedMaterials = mats;
            }
        }

        private static void FitModelToTargetBounds(GameObject model, GameObject target)
        {
            Bounds targetBounds = CalculateBounds(target, excludeChild: model.transform);
            Bounds modelBounds = CalculateBounds(model, excludeChild: null);

            if (modelBounds.size.sqrMagnitude <= 0.0001f || targetBounds.size.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            float scaleX = targetBounds.size.x / Mathf.Max(0.01f, modelBounds.size.x);
            float scaleY = targetBounds.size.y / Mathf.Max(0.01f, modelBounds.size.y);
            float scaleZ = targetBounds.size.z / Mathf.Max(0.01f, modelBounds.size.z);
            float uniformScale = Mathf.Min(scaleX, Mathf.Min(scaleY, scaleZ));

            model.transform.localScale = Vector3.one * uniformScale;
            model.transform.position = targetBounds.center;
        }

        private static Bounds CalculateBounds(GameObject go, Transform excludeChild)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            bool started = false;
            Bounds bounds = new Bounds(go.transform.position, Vector3.zero);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (excludeChild != null && renderers[i].transform.IsChildOf(excludeChild))
                {
                    continue;
                }

                if (!started)
                {
                    bounds = renderers[i].bounds;
                    started = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            return bounds;
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == name) return all[i].gameObject;
                }
            }
            return null;
        }
    }
}
#endif

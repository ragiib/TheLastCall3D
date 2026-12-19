#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep2MaterialsAndUVs
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string MaterialsFolder = "Assets/_Project/Materials/Art";
        private const string GeneratedMeshesFolder = "Assets/_Project/Art/GeneratedMeshes";

        private static readonly HashSet<string> SkipNames = new HashSet<string>
        {
            "House_Clock_Frozen",
            "Clock_Face",
            "Clock_Pin",
            "HourHand",
            "MinuteHand",
            "Pickup_HouseKey",
            "Living_Note",
            "Final_Note_BedroomB",
            "Photo_Image",
            "Photo_Default",
            "House_Photo_Alt",
            "Final_Photo_Hall_Alt",
            "Phone_Base",
            "Phone_Handset",
            "Entity_Body",
            "Entity_Head"
        };

        [MenuItem("TheLastCall/Art/2 Materials and UVs")]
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
                Debug.LogError($"[Art Step 2] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ApplyToOpenScene(scene);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void ApplyToOpenScene(Scene scene)
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(GeneratedMeshesFolder);

            Dictionary<string, Material> mats = BuildArtMaterials();
            Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
            int meshAssigned = 0;
            int matAssigned = 0;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                MeshFilter[] filters = roots[r].GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    MeshFilter mf = filters[i];
                    GameObject go = mf.gameObject;

                    if (ShouldSkipObject(go))
                    {
                        continue;
                    }

                    Mesh srcMesh = mf.sharedMesh;
                    if (srcMesh == null)
                    {
                        continue;
                    }

                    bool isCubeMesh = srcMesh.name == "Cube" || srcMesh.name.StartsWith("BoxUV_");
                    if (isCubeMesh)
                    {
                        Vector3 ws = go.transform.lossyScale;
                        float maxDim = Mathf.Max(Mathf.Abs(ws.x), Mathf.Max(Mathf.Abs(ws.y), Mathf.Abs(ws.z)));
                        float tileSize = (go.name.StartsWith("Segment_") && maxDim >= 2.5f) ? 2.0f : 1.0f;
                        if (go.name == "Exterior_Ground")
                        {
                            tileSize = 4.0f;
                        }

                        string key = BuildMeshKey(ws, tileSize);
                        if (!meshCache.TryGetValue(key, out Mesh boxMesh))
                        {
                            boxMesh = GetOrCreateBoxUVMesh(key, ws, tileSize);
                            meshCache[key] = boxMesh;
                        }

                        mf.sharedMesh = boxMesh;
                        meshAssigned++;
                    }

                    Renderer renderer = go.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        Material targetMat = PickMaterialForObject(go, mats);
                        if (targetMat != null)
                        {
                            renderer.sharedMaterial = targetMat;
                            matAssigned++;
                        }
                    }
                }
            }

            Debug.Log($"[Art Step 2] Complete: assigned {meshAssigned} box-UV meshes ({meshCache.Count} unique cached), {matAssigned} PBR materials.");
        }

        private static bool ShouldSkipObject(GameObject go)
        {
            if (SkipNames.Contains(go.name))
            {
                return true;
            }

            if (go.name.StartsWith("Art_") || go.name.StartsWith("Entity_"))
            {
                return true;
            }

            Transform p = go.transform.parent;
            while (p != null)
            {
                if (p.name.StartsWith("PhotoFrame_") || p.name == "House_Clock_Frozen" || p.name == "Final_Phone" || p.name == "Entity_Stalker")
                {
                    return true;
                }
                p = p.parent;
            }

            return false;
        }

        private static Material PickMaterialForObject(GameObject go, Dictionary<string, Material> mats)
        {
            string n = go.name;
            string parentName = go.transform.parent != null ? go.transform.parent.name : string.Empty;

            if (n == "Exterior_Ground" || n.StartsWith("Boundary_")) return mats["ground"];
            if (n.StartsWith("Tree_")) return mats["door_wood"];
            if (n.StartsWith("Porch_Slab")) return mats["porch_stone"];
            if (n.StartsWith("Porch_Roof") || n.StartsWith("Porch_Pillar")) return mats["door_wood"];
            if (n == "Roof_Slab") return mats["ceiling"];
            if (n.StartsWith("GroundFloor_Slab") || n.StartsWith("FirstFloor_")) return mats["floor_wood"];
            if (n.StartsWith("Step_")) return mats["floor_wood"];
            if (n.StartsWith("Final_Kitchen_TileFloor")) return mats["kitchen_tile"];
            if (n == "DoorPanel" || n.StartsWith("Door_Left") || n.StartsWith("Door_Right")) return mats["door_wood"];

            if (n.Contains("Sofa") || n.Contains("Mattress")) return mats["fabric"];
            if (n.Contains("Table") || n.Contains("Chair") || n.Contains("Desk") || n.Contains("Cabinet") ||
                n.Contains("Drawer") || n.Contains("Bed_") || parentName.StartsWith("Hide_"))
            {
                return mats["furniture_wood"];
            }

            if (parentName.StartsWith("GF_Wall_LivingKitchen") || parentName.StartsWith("FF_Wall_Bedroom"))
            {
                return mats["wallpaper"];
            }

            if (parentName.StartsWith("GF_Wall_Mid") || parentName.StartsWith("GF_Wall_HallArch"))
            {
                return mats["wall_hall"];
            }

            if (parentName.StartsWith("GF_Wall_") || parentName.StartsWith("FF_Wall_"))
            {
                return mats["wall_plaster"];
            }

            return null;
        }

        private static Dictionary<string, Material> BuildArtMaterials()
        {
            return new Dictionary<string, Material>
            {
                ["floor_wood"] = CreateOrUpdateMat("Mat_Art_FloorWood", "floor_wood", new Color(0.86f, 0.80f, 0.76f), 0.24f, 1.0f),
                ["door_wood"] = CreateOrUpdateMat("Mat_Art_DoorWood", "dark_wood", new Color(0.76f, 0.70f, 0.66f), 0.22f, 1.0f),
                ["furniture_wood"] = CreateOrUpdateMat("Mat_Art_FurnitureWood", "dark_wood", new Color(0.85f, 0.76f, 0.70f), 0.26f, 0.9f),
                ["wall_plaster"] = CreateOrUpdateMat("Mat_Art_WallPlaster", "wall_plaster", new Color(0.82f, 0.84f, 0.88f), 0.12f, 0.9f),
                ["wall_hall"] = CreateOrUpdateMat("Mat_Art_WallHall", "wall_plaster", new Color(0.76f, 0.80f, 0.82f), 0.14f, 0.9f),
                ["wallpaper"] = CreateOrUpdateMat("Mat_Art_Wallpaper", "wallpaper", new Color(0.80f, 0.82f, 0.78f), 0.12f, 0.8f),
                ["kitchen_tile"] = CreateOrUpdateMat("Mat_Art_KitchenTile", "kitchen_tile", new Color(0.84f, 0.86f, 0.88f), 0.34f, 1.1f),
                ["ceiling"] = CreateOrUpdateMat("Mat_Art_Ceiling", "ceiling_plaster", new Color(0.74f, 0.76f, 0.80f), 0.10f, 0.7f),
                ["fabric"] = CreateOrUpdateMat("Mat_Art_Fabric", "fabric", new Color(0.80f, 0.76f, 0.84f), 0.10f, 1.0f),
                ["porch_stone"] = CreateOrUpdateMat("Mat_Art_PorchStone", "porch_stone", new Color(0.80f, 0.82f, 0.86f), 0.28f, 1.0f),
                ["ground"] = CreateOrUpdateMat("Mat_Art_Ground", "ground", new Color(0.78f, 0.80f, 0.76f), 0.18f, 1.0f)
            };
        }

        private static Material CreateOrUpdateMat(string matName, string texFolder, Color tint, float smoothness, float normalScale)
        {
            string matPath = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            string folder = $"{ArtFallbackTextures.TexturesRoot}/{texFolder}";
            Texture2D diff = FindTextureInFolder(folder, "diffuse", "albedo", "color");
            Texture2D norm = FindTextureInFolder(folder, "normal", "nrm");

            if (diff != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", diff);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", tint);
            }

            if (norm != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", norm);
                mat.SetFloat("_BumpScale", normalScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D FindTextureInFolder(string folder, params string[] keywords)
        {
            if (!Directory.Exists(folder))
            {
                return null;
            }

            string[] files = Directory.GetFiles(folder);
            for (int k = 0; k < keywords.Length; k++)
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string f = files[i];
                    if (f.EndsWith(".meta")) continue;
                    string lower = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                    if (lower.Contains(keywords[k]))
                    {
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'));
                    }
                }
            }

            return null;
        }

        private static string BuildMeshKey(Vector3 scale, float tileSize)
        {
            float sx = Mathf.Round(Mathf.Abs(scale.x) * 100.0f) / 100.0f;
            float sy = Mathf.Round(Mathf.Abs(scale.y) * 100.0f) / 100.0f;
            float sz = Mathf.Round(Mathf.Abs(scale.z) * 100.0f) / 100.0f;
            float ts = Mathf.Round(tileSize * 100.0f) / 100.0f;
            return $"BoxUV_{sx:0.00}_{sy:0.00}_{sz:0.00}_t{ts:0.00}".Replace('.', 'p');
        }

        private static Mesh GetOrCreateBoxUVMesh(string key, Vector3 scale, float tileSize)
        {
            string assetPath = $"{GeneratedMeshesFolder}/{key}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            Mesh mesh = Object.Instantiate(src);
            Object.DestroyImmediate(temp);

            mesh.name = key;
            Vector3[] verts = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uvs = new Vector2[verts.Length];

            float sx = Mathf.Abs(scale.x);
            float sy = Mathf.Abs(scale.y);
            float sz = Mathf.Abs(scale.z);
            float invTile = 1.0f / Mathf.Max(0.1f, tileSize);

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = normals[i];
                Vector3 v = verts[i];

                if (Mathf.Abs(n.x) > 0.5f)
                {
                    uvs[i] = new Vector2((v.z + 0.5f) * sz * invTile, (v.y + 0.5f) * sy * invTile);
                }
                else if (Mathf.Abs(n.y) > 0.5f)
                {
                    uvs[i] = new Vector2((v.x + 0.5f) * sx * invTile, (v.z + 0.5f) * sz * invTile);
                }
                else
                {
                    uvs[i] = new Vector2((v.x + 0.5f) * sx * invTile, (v.y + 0.5f) * sy * invTile);
                }
            }

            mesh.uv = uvs;
            Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Replace('\\', '/').Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif

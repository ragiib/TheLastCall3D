#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep3ArchitecturalDetail
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string RootName = "Art_Detail";

        [MenuItem("TheLastCall/Art/3 Architectural Detail")]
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
                Debug.LogError($"[Art Step 3] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            BuildDetail(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void BuildDetail(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }

            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Art/Mat_Art_DoorWood.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_House_Trim.mat");
            Material fabricMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Art/Mat_Art_Fabric.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_House_Paper.mat");

            GameObject root = new GameObject(RootName);
            int pieces = 0;

            // 1. Baseboards (0.12 m high, 0.02 m deep) along major interior wall runs (avoiding door gaps)
            pieces += AddTrim(root.transform, "Base_GF_North_Living", new Vector3(-3.0f, 0.06f, 10.89f), new Vector3(6.2f, 0.12f, 0.02f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_North_Kitchen", new Vector3(3.25f, 0.06f, 10.89f), new Vector3(5.3f, 0.12f, 0.02f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_West_Living", new Vector3(-5.89f, 0.06f, 8.25f), new Vector3(0.02f, 0.12f, 5.3f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_East_Kitchen", new Vector3(5.89f, 0.06f, 8.25f), new Vector3(0.02f, 0.12f, 5.3f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_LivingKitchen_W", new Vector3(0.39f, 0.06f, 8.25f), new Vector3(0.02f, 0.12f, 5.3f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_LivingKitchen_E", new Vector3(0.61f, 0.06f, 8.25f), new Vector3(0.02f, 0.12f, 5.3f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_HallSouth_L", new Vector3(-2.7f, 0.06f, 0.11f), new Vector3(2.2f, 0.12f, 0.02f), woodMat);
            pieces += AddTrim(root.transform, "Base_GF_HallSouth_R", new Vector3(0.6f, 0.06f, 0.11f), new Vector3(2.0f, 0.12f, 0.02f), woodMat);

            // 2. Thin ceiling cornices in main ground-floor rooms and landing
            pieces += AddTrim(root.transform, "Cornice_Living_N", new Vector3(-2.75f, 2.94f, 10.86f), new Vector3(6.3f, 0.12f, 0.06f), woodMat);
            pieces += AddTrim(root.transform, "Cornice_Living_W", new Vector3(-5.86f, 2.94f, 8.25f), new Vector3(0.06f, 0.12f, 5.3f), woodMat);
            pieces += AddTrim(root.transform, "Cornice_Kitchen_N", new Vector3(3.25f, 2.94f, 10.86f), new Vector3(5.3f, 0.12f, 0.06f), woodMat);
            pieces += AddTrim(root.transform, "Cornice_Hall_S", new Vector3(-1.1f, 2.94f, 0.14f), new Vector3(5.4f, 0.12f, 0.06f), woodMat);
            pieces += AddTrim(root.transform, "Cornice_Landing_W", new Vector3(-5.86f, 6.14f, 8.25f), new Vector3(0.06f, 0.12f, 5.3f), woodMat);

            // 3. Door architrave frames on both sides of every door opening (1.0 x 2.1 m)
            pieces += AddDoorFrame(root.transform, "DoorFrame_Front", new Vector3(-1.0f, 0.0f, 0.0f), 0.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_Living", new Vector3(-1.0f, 0.0f, 5.5f), 0.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_Kitchen", new Vector3(3.5f, 0.0f, 5.5f), 0.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_Landing", new Vector3(-5.0f, 3.2f, 5.5f), 0.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_BedroomA", new Vector3(-2.0f, 3.2f, 7.5f), 90.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_BedroomB", new Vector3(3.5f, 3.2f, 5.5f), 0.0f, woodMat);
            pieces += AddDoorFrame(root.transform, "DoorFrame_Bathroom", new Vector3(3.5f, 3.2f, 3.0f), 0.0f, woodMat);

            // 4. Window frames & sills (1.6 x 1.2 m, bottom 0.9 m)
            pieces += AddWindowFrame(root.transform, "Win_GF_South", new Vector3(3.5f, 0.9f, 0.0f), 0.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_GF_North_Liv", new Vector3(-3.0f, 0.9f, 11.0f), 0.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_GF_North_Kit", new Vector3(3.5f, 0.9f, 11.0f), 0.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_GF_West_Liv", new Vector3(-6.0f, 0.9f, 8.2f), 90.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_GF_East_Hall", new Vector3(6.0f, 0.9f, 2.6f), 90.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_GF_East_Kit", new Vector3(6.0f, 0.9f, 8.2f), 90.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_FF_North_BedA", new Vector3(0.0f, 4.1f, 11.0f), 0.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_FF_West_Land", new Vector3(-6.0f, 4.1f, 8.2f), 90.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_FF_East_BedB", new Vector3(6.0f, 4.1f, 8.2f), 90.0f, 1.6f, 1.2f, woodMat);
            pieces += AddWindowFrame(root.transform, "Win_FF_South_Bath", new Vector3(4.0f, 4.2f, 0.0f), 0.0f, 1.4f, 1.1f, woodMat);

            // 5. Stair side skirting & simple handrail along stairwell divider wall (X = -4.14, outside walk path)
            GameObject handrail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handrail.name = "Art_Stair_Handrail";
            Object.DestroyImmediate(handrail.GetComponent<Collider>());
            handrail.transform.SetParent(root.transform, false);
            handrail.transform.position = new Vector3(-4.16f, 2.55f, 3.26f);
            handrail.transform.rotation = Quaternion.Euler(-35.5f, 0.0f, 0.0f);
            handrail.transform.localScale = new Vector3(0.06f, 0.06f, 5.4f);
            handrail.GetComponent<Renderer>().sharedMaterial = woodMat;
            pieces++;

            pieces += AddTrim(root.transform, "Stair_Post_Bottom", new Vector3(-4.16f, 0.55f, 1.05f), new Vector3(0.08f, 1.1f, 0.08f), woodMat);
            pieces += AddTrim(root.transform, "Stair_Post_Top", new Vector3(-4.16f, 3.55f, 5.45f), new Vector3(0.08f, 0.9f, 0.08f), woodMat);

            // 6. Fireplace mantel block in Living Room (West wall south of window)
            pieces += AddTrim(root.transform, "Fireplace_Surround", new Vector3(-5.78f, 0.6f, 6.4f), new Vector3(0.24f, 1.2f, 1.4f), woodMat);
            pieces += AddTrim(root.transform, "Fireplace_Mantel", new Vector3(-5.72f, 1.24f, 6.4f), new Vector3(0.36f, 0.09f, 1.6f), woodMat);

            // 7. Flat fabric curtains flanking the two Living Room windows
            pieces += AddCurtain(root.transform, "Curtain_Liv_N_L", new Vector3(-3.98f, 1.45f, 10.80f), 0.0f, fabricMat);
            pieces += AddCurtain(root.transform, "Curtain_Liv_N_R", new Vector3(-2.02f, 1.45f, 10.80f), 0.0f, fabricMat);
            pieces += AddCurtain(root.transform, "Curtain_Liv_W_L", new Vector3(-5.80f, 1.45f, 7.22f), 90.0f, fabricMat);
            pieces += AddCurtain(root.transform, "Curtain_Liv_W_R", new Vector3(-5.80f, 1.45f, 9.18f), 90.0f, fabricMat);

            Debug.Log($"[Art Step 3] Built {pieces} decorative architectural trim element(s) under '{RootName}' (zero colliders).");
        }

        private static int AddDoorFrame(Transform parent, string name, Vector3 center, float yaw, Material mat)
        {
            GameObject group = new GameObject("Art_" + name);
            group.transform.SetParent(parent, false);
            group.transform.SetPositionAndRotation(center, Quaternion.Euler(0.0f, yaw, 0.0f));

            AddTrim(group.transform, "L", new Vector3(-0.54f, 1.05f, 0.0f), new Vector3(0.08f, 2.18f, 0.26f), mat);
            AddTrim(group.transform, "R", new Vector3(0.54f, 1.05f, 0.0f), new Vector3(0.08f, 2.18f, 0.26f), mat);
            AddTrim(group.transform, "Top", new Vector3(0.0f, 2.14f, 0.0f), new Vector3(1.16f, 0.08f, 0.28f), mat);
            return 3;
        }

        private static int AddWindowFrame(Transform parent, string name, Vector3 bottomCenter, float yaw, float width, float height, Material mat)
        {
            GameObject group = new GameObject("Art_" + name);
            group.transform.SetParent(parent, false);
            group.transform.SetPositionAndRotation(bottomCenter, Quaternion.Euler(0.0f, yaw, 0.0f));

            AddTrim(group.transform, "Sill", new Vector3(0.0f, -0.02f, 0.0f), new Vector3(width + 0.18f, 0.06f, 0.30f), mat);
            AddTrim(group.transform, "Top", new Vector3(0.0f, height + 0.02f, 0.0f), new Vector3(width + 0.12f, 0.06f, 0.24f), mat);
            AddTrim(group.transform, "L", new Vector3(-(width * 0.5f) - 0.03f, height * 0.5f, 0.0f), new Vector3(0.06f, height, 0.24f), mat);
            AddTrim(group.transform, "R", new Vector3((width * 0.5f) + 0.03f, height * 0.5f, 0.0f), new Vector3(0.06f, height, 0.24f), mat);
            AddTrim(group.transform, "Mullion", new Vector3(0.0f, height * 0.5f, 0.0f), new Vector3(0.035f, height, 0.06f), mat);
            return 5;
        }

        private static int AddCurtain(Transform parent, string name, Vector3 pos, float yaw, Material mat)
        {
            GameObject cur = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cur.name = "Art_" + name;
            Object.DestroyImmediate(cur.GetComponent<Collider>());
            cur.transform.SetParent(parent, false);
            cur.transform.SetPositionAndRotation(pos, Quaternion.Euler(0.0f, yaw, 0.0f));
            cur.transform.localScale = new Vector3(0.38f, 1.8f, 0.04f);
            cur.GetComponent<Renderer>().sharedMaterial = mat;
            return 1;
        }

        private static int AddTrim(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Art_" + name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
            return 1;
        }
    }
}
#endif

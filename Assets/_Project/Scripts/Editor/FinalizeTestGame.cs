#if UNITY_EDITOR
using System.IO;
using TheLastCall.AI;
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools
{
    public static class FinalizeTestGame
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string VolumeProfilePath = MaterialsFolder + "/House_VolumeProfile.asset";
        private const string Prefix = "Final_";

        [MenuItem("TheLastCall/Finalize Test Game")]
        public static void FinalizeScene()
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
                Debug.LogError($"Scene not found at '{ScenePath}'. Run 'TheLastCall/Build House Chapter 1' first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RemovePreviousObjects(scene);
            EnsureFolderExists(MaterialsFolder);

            // 1. Final_Systems (GameFlow, TitleScreen, ObjectiveHints, FinalChoiceUI)
            GameObject systems = new GameObject(Prefix + "Systems");
            systems.AddComponent<GameFlow>();
            systems.AddComponent<TitleScreen>();
            systems.AddComponent<ObjectiveHints>();
            systems.AddComponent<FinalChoiceUI>();

            // 2. Wire all story draft text onto existing scene props
            WireExistingHouseText(scene);

            // 3. Bedroom_B bedside table, phone, note, and trigger zone
            BuildBedroomBStoryProps();

            // 4. Kitchen checkpoint zone
            CreateCheckpointZone(
                Prefix + "Checkpoint_Kitchen",
                new Vector3(3.5f, 1.5f, 6.4f),
                new Vector3(2.2f, 3.0f, 1.8f),
                new Vector3(3.5f, 0.05f, 6.4f));

            // 5. Balance StalkerEntity & CheckpointSystem for a finishable playthrough
            ApplyGameplayBalance(scene);

            // 6. Atmosphere polish: URP Volume Profile, distinct room materials, camera PostFX
            SetupPostProcessing(scene);
            ApplyDistinctRoomMaterials(scene);
            int shadowLights = AuditLights();

            // 7. Set House_Ch1 as the only scene in Build Settings
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
            {
                Debug.Log($"Test game finalized (shadow-casting lights: {shadowLights})");
            }
            else
            {
                Debug.LogError($"Failed to save '{ScenePath}'.");
            }
        }

        [MenuItem("TheLastCall/Build Windows Game")]
        public static void BuildWindowsGame()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            string buildFolder = "Builds/TheLastCall";
            string exePath = Path.Combine(buildFolder, "TheLastCall.exe");
            Directory.CreateDirectory(buildFolder);

            PlayerSettings.productName = "THE LAST CALL";

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] SUCCESS: {Path.GetFullPath(exePath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0.1}s)");
            }
            else
            {
                Debug.LogError($"[Build] FAILED ({summary.result}) with {summary.totalErrors} error(s). Output target: {Path.GetFullPath(exePath)}");
            }
        }

        private static void WireExistingHouseText(Scene scene)
        {
            // Living room note
            ReadableNote[] notes = Object.FindObjectsByType<ReadableNote>(FindObjectsSortMode.None);
            for (int i = 0; i < notes.Length; i++)
            {
                if (notes[i].gameObject.name == "Living_Note")
                {
                    SerializedObject so = new SerializedObject(notes[i]);
                    so.FindProperty("title").stringValue = TestStoryText.LivingNoteTitle;
                    so.FindProperty("body").stringValue = TestStoryText.LivingNoteBody;
                    so.FindProperty("flagToSet").stringValue = StoryFlags.NoteRead_1;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Frozen clock inspect text + subtle emissive clock face edge
            InspectableObject[] inspectables = Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None);
            for (int i = 0; i < inspectables.Length; i++)
            {
                if (inspectables[i].gameObject.name == "House_Clock_Frozen")
                {
                    SerializedObject so = new SerializedObject(inspectables[i]);
                    so.FindProperty("prompt").stringValue = "Inspect clock";
                    so.FindProperty("speaker").stringValue = string.Empty;
                    so.FindProperty("subtitleText").stringValue = TestStoryText.ClockInspectText;
                    so.FindProperty("duration").floatValue = 3.5f;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    Transform face = inspectables[i].transform.Find("Clock_Face");
                    if (face != null)
                    {
                        Material clockGlow = LoadOrCreateMaterial("Mat_Clock_FaceEmissive", new Color(0.82f, 0.78f, 0.70f), 0.1f, new Color(0.18f, 0.16f, 0.12f));
                        face.GetComponent<Renderer>().sharedMaterial = clockGlow;
                    }
                }
            }

            // Hall photo procedural 4-figure & 3-figure silhouettes + PhotosChanged swap
            Transform hallFrame = FindTransformInScene(scene, "PhotoFrame_Hall_01");
            if (hallFrame != null)
            {
                Texture2D fourTex = CreateAndSaveSilhouetteTexture("Tex_Photo_FourFigures", includeSmallest: true);
                Texture2D threeTex = CreateAndSaveSilhouetteTexture("Tex_Photo_ThreeFigures", includeSmallest: false);

                Material matFour = LoadOrCreateTexturedMaterial("Mat_HallPhoto_Four", fourTex);
                Material matThree = LoadOrCreateTexturedMaterial("Mat_HallPhoto_Three", threeTex);

                Transform defaultQuad = hallFrame.Find("Photo_Image");
                if (defaultQuad != null)
                {
                    defaultQuad.GetComponent<Renderer>().sharedMaterial = matFour;
                }

                // Remove old generated swap children if re-running
                Transform oldAlt = hallFrame.Find(Prefix + "Photo_Hall_Alt");
                if (oldAlt != null) Object.DestroyImmediate(oldAlt.gameObject);
                Transform oldBefore = hallFrame.Find(Prefix + "HallInspect_Before");
                if (oldBefore != null) Object.DestroyImmediate(oldBefore.gameObject);
                Transform oldAfter = hallFrame.Find(Prefix + "HallInspect_After");
                if (oldAfter != null) Object.DestroyImmediate(oldAfter.gameObject);

                GameObject altQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                altQuad.name = Prefix + "Photo_Hall_Alt";
                altQuad.transform.SetParent(hallFrame, false);
                altQuad.transform.localPosition = new Vector3(0.0f, 0.0f, -0.026f);
                altQuad.transform.localScale = new Vector3(0.46f, 0.34f, 1.0f);
                altQuad.GetComponent<Renderer>().sharedMaterial = matThree;
                Object.DestroyImmediate(altQuad.GetComponent<Collider>());
                altQuad.SetActive(false);

                GameObject beforeInspect = CreatePhotoInspectChild(
                    hallFrame,
                    Prefix + "HallInspect_Before",
                    TestStoryText.HallPhotoBeforeText,
                    TestStoryText.FlagHallPhotoSeen);

                GameObject afterInspect = CreatePhotoInspectChild(
                    hallFrame,
                    Prefix + "HallInspect_After",
                    TestStoryText.HallPhotoAfterText,
                    string.Empty);
                afterInspect.SetActive(false);

                WorldStateObject ws = hallFrame.GetComponent<WorldStateObject>();
                if (ws == null) ws = hallFrame.gameObject.AddComponent<WorldStateObject>();

                SerializedObject soWs = new SerializedObject(ws);
                soWs.FindProperty("flag").stringValue = TestStoryText.FlagPhotosChanged;

                SerializedProperty showSet = soWs.FindProperty("showWhenSet");
                showSet.arraySize = 2;
                showSet.GetArrayElementAtIndex(0).objectReferenceValue = altQuad;
                showSet.GetArrayElementAtIndex(1).objectReferenceValue = afterInspect;

                SerializedProperty showNotSet = soWs.FindProperty("showWhenNotSet");
                showNotSet.arraySize = 2;
                showNotSet.GetArrayElementAtIndex(0).objectReferenceValue = defaultQuad != null ? defaultQuad.gameObject : null;
                showNotSet.GetArrayElementAtIndex(1).objectReferenceValue = beforeInspect;
                soWs.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreatePhotoInspectChild(Transform parent, string name, string text, string flagToSet)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(0.0f, 0.0f, -0.03f);
            BoxCollider box = obj.AddComponent<BoxCollider>();
            box.size = new Vector3(0.56f, 0.44f, 0.06f);

            InspectableObject inspect = obj.AddComponent<InspectableObject>();
            SerializedObject so = new SerializedObject(inspect);
            so.FindProperty("prompt").stringValue = "Inspect photo";
            so.FindProperty("speaker").stringValue = string.Empty;
            so.FindProperty("subtitleText").stringValue = text;
            so.FindProperty("duration").floatValue = 3.5f;
            so.FindProperty("flagToSet").stringValue = flagToSet;
            so.ApplyModifiedPropertiesWithoutUndo();
            return obj;
        }

        private static void BuildBedroomBStoryProps()
        {
            const float ffY = 3.2f;
            Material woodMat = LoadOrCreateMaterial("Mat_House_Trim", new Color(0.12f, 0.09f, 0.08f), 0.2f);
            Material phoneMat = LoadOrCreateMaterial("Mat_Final_Phone", new Color(0.06f, 0.06f, 0.07f), 0.45f);
            Material paperMat = LoadOrCreateMaterial("Mat_House_Paper", new Color(0.81f, 0.77f, 0.69f), 0.05f);

            // Bedside table + Final_Phone in Bedroom_B
            GameObject bedside = CreateBox(Prefix + "BedsideTable", null, new Vector3(2.9f, ffY + 0.36f, 9.6f), new Vector3(0.55f, 0.72f, 0.55f), woodMat);

            GameObject phone = new GameObject(Prefix + "Phone");
            phone.transform.SetPositionAndRotation(new Vector3(2.9f, ffY + 0.76f, 9.6f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            CreateBox("Phone_Base", phone.transform, Vector3.zero, new Vector3(0.24f, 0.09f, 0.20f), phoneMat);
            CreateBox("Phone_Handset", phone.transform, new Vector3(0.0f, 0.075f, 0.0f), new Vector3(0.28f, 0.05f, 0.06f), phoneMat);

            // Trigger zone covering Bedroom_B entry
            GameObject triggerObj = new GameObject(Prefix + "Trigger_BedroomB");
            triggerObj.transform.position = new Vector3(4.0f, ffY + 1.5f, 7.0f);
            BoxCollider triggerBox = triggerObj.AddComponent<BoxCollider>();
            triggerBox.isTrigger = true;
            triggerBox.size = new Vector3(3.6f, 3.0f, 2.8f);

            PhoneProp phoneProp = phone.AddComponent<PhoneProp>();
            SerializedObject soPhone = new SerializedObject(phoneProp);
            soPhone.FindProperty("ringTriggerZone").objectReferenceValue = triggerBox;
            soPhone.ApplyModifiedPropertiesWithoutUndo();

            // Side desk + Bedroom_B note
            CreateBox(Prefix + "BedroomB_Desk", null, new Vector3(5.3f, ffY + 0.36f, 7.2f), new Vector3(0.65f, 0.72f, 0.85f), woodMat);
            GameObject noteObj = CreateBox(Prefix + "Note_BedroomB", null, new Vector3(5.3f, ffY + 0.735f, 7.2f), new Vector3(0.28f, 0.03f, 0.36f), paperMat);

            ReadableNote note = noteObj.AddComponent<ReadableNote>();
            SerializedObject soNote = new SerializedObject(note);
            soNote.FindProperty("title").stringValue = TestStoryText.BedroomNoteTitle;
            soNote.FindProperty("body").stringValue = TestStoryText.BedroomNoteBody;
            soNote.FindProperty("flagToSet").stringValue = TestStoryText.FlagNoteRead2;
            soNote.ApplyModifiedPropertiesWithoutUndo();

            _ = bedside;
        }

        private static void ApplyGameplayBalance(Scene scene)
        {
            StalkerEntity entity = Object.FindAnyObjectByType<StalkerEntity>();
            if (entity != null)
            {
                SerializedObject so = new SerializedObject(entity);
                so.FindProperty("chaseSpeed").floatValue = 4.2f;
                so.FindProperty("sightRange").floatValue = 10.0f;
                so.FindProperty("sightRangeFlashlight").floatValue = 14.0f;
                so.FindProperty("loseSightTime").floatValue = 3.0f;
                so.FindProperty("searchTime").floatValue = 8.0f;
                so.FindProperty("activateFlag").stringValue = StoryFlags.HeardVoice;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            CheckpointSystem checkpoint = Object.FindAnyObjectByType<CheckpointSystem>();
            if (checkpoint != null)
            {
                SerializedObject so = new SerializedObject(checkpoint);
                so.FindProperty("entityDormantAfterRespawn").floatValue = 10.0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            _ = scene;
        }

        private static void SetupPostProcessing(Scene scene)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            Vignette vignette = GetOrAdd<Vignette>(profile);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            FilmGrain grain = GetOrAdd<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.6f);

            ColorAdjustments colorAdj = GetOrAdd<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(-0.25f);
            colorAdj.saturation.Override(-22.0f);
            colorAdj.colorFilter.Override(new Color(0.88f, 0.93f, 1.0f, 1.0f));

            Bloom bloom = GetOrAdd<Bloom>(profile);
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(0.95f);

            EditorUtility.SetDirty(profile);

            GameObject volumeObj = new GameObject(Prefix + "PostFX");
            Volume volume = volumeObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null)
                {
                    camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                }
                camData.renderPostProcessing = true;
            }

            _ = scene;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
            {
                return existing;
            }

            T created = profile.Add<T>(true);
            created.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(created, profile);
            return created;
        }

        private static void ApplyDistinctRoomMaterials(Scene scene)
        {
            Material wallHall = LoadOrCreateMaterial("Mat_Wall_Hall", new Color(0.24f, 0.25f, 0.26f), 0.1f);
            Material wallLiving = LoadOrCreateMaterial("Mat_Wall_Living", new Color(0.22f, 0.24f, 0.22f), 0.08f);
            Material wallKitchen = LoadOrCreateMaterial("Mat_Wall_Kitchen", new Color(0.26f, 0.27f, 0.28f), 0.25f);
            Material wallBedroom = LoadOrCreateMaterial("Mat_Wall_Bedroom", new Color(0.23f, 0.21f, 0.24f), 0.08f);
            Material floorWood = LoadOrCreateMaterial("Mat_Floor_Wood", new Color(0.18f, 0.13f, 0.10f), 0.24f);
            Material floorTile = LoadOrCreateMaterial("Mat_Floor_KitchenTile", new Color(0.20f, 0.21f, 0.22f), 0.35f);

            ApplyMaterialByNamePrefix(scene, "GF_Wall_Mid", wallHall);
            ApplyMaterialByNamePrefix(scene, "GF_Wall_HallArch", wallHall);
            ApplyMaterialByNamePrefix(scene, "GF_Wall_LivingKitchen", wallLiving);
            ApplyMaterialByNamePrefix(scene, "GF_Wall_North", wallKitchen);
            ApplyMaterialByNamePrefix(scene, "FF_Wall_Bedroom", wallBedroom);
            ApplyMaterialByNamePrefix(scene, "GroundFloor_Slab", floorWood);

            // Subtle distinct kitchen tile overlay panel flush just above slab (y = 0.004)
            CreateBox(Prefix + "Kitchen_TileFloor", null, new Vector3(3.25f, 0.004f, 8.25f), new Vector3(5.3f, 0.008f, 5.3f), floorTile);
            GameObject tileObj = FindRootObjectByName(scene, Prefix + "Kitchen_TileFloor");
            if (tileObj != null)
            {
                Object.DestroyImmediate(tileObj.GetComponent<Collider>());
            }
        }

        private static void ApplyMaterialByNamePrefix(Scene scene, string namePrefix, Material mat)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] children = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i].name.StartsWith(namePrefix))
                    {
                        Renderer[] renderers = children[i].GetComponentsInChildren<Renderer>(true);
                        for (int k = 0; k < renderers.Length; k++)
                        {
                            renderers[k].sharedMaterial = mat;
                        }
                    }
                }
            }
        }

        private static int AuditLights()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            int shadowCount = 0;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].shadows != LightShadows.None)
                {
                    shadowCount++;
                    if (shadowCount > 4)
                    {
                        lights[i].shadows = LightShadows.None;
                        shadowCount--;
                    }
                }
            }
            return shadowCount;
        }

        private static Texture2D CreateAndSaveSilhouetteTexture(string fileName, bool includeSmallest)
        {
            string path = $"{MaterialsFolder}/{fileName}.png";
            const int w = 256;
            const int h = 192;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color bg = new Color(0.54f, 0.50f, 0.44f, 1.0f);
            Color fig = new Color(0.08f, 0.08f, 0.09f, 1.0f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float grad = 0.85f + (0.2f * (y / (float)h));
                    tex.SetPixel(x, y, bg * grad);
                }
            }

            // Three taller figures (parents + Adrian)
            DrawSilhouette(tex, 58, 125, 22, 18, fig);
            DrawSilhouette(tex, 114, 118, 20, 17, fig);
            DrawSilhouette(tex, 166, 98, 17, 14, fig);

            // Optional fourth smallest figure (Mia)
            if (includeSmallest)
            {
                DrawSilhouette(tex, 208, 72, 13, 11, fig);
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void DrawSilhouette(Texture2D tex, int cx, int bodyHeight, int halfShoulder, int headRadius, Color col)
        {
            int bottom = 12;
            for (int y = bottom; y < bottom + bodyHeight && y < tex.height; y++)
            {
                for (int x = cx - halfShoulder; x <= cx + halfShoulder; x++)
                {
                    if (x >= 0 && x < tex.width) tex.SetPixel(x, y, col);
                }
            }

            int headCy = bottom + bodyHeight + headRadius - 2;
            for (int y = headCy - headRadius; y <= headCy + headRadius; y++)
            {
                for (int x = cx - headRadius; x <= cx + headRadius; x++)
                {
                    if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) continue;
                    int dx = x - cx;
                    int dy = y - headCy;
                    if ((dx * dx) + (dy * dy) <= headRadius * headRadius)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static void CreateCheckpointZone(string name, Vector3 triggerCenter, Vector3 triggerSize, Vector3 spawnPos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = triggerCenter;
            BoxCollider box = obj.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = triggerSize;

            GameObject spawn = new GameObject("SpawnPoint");
            spawn.transform.SetParent(obj.transform, false);
            spawn.transform.position = spawnPos;

            CheckpointZone zone = obj.AddComponent<CheckpointZone>();
            SerializedObject so = new SerializedObject(zone);
            so.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            if (parent != null) box.transform.SetParent(parent, false);
            box.transform.localPosition = pos;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = scale;
            if (mat != null) box.GetComponent<Renderer>().sharedMaterial = mat;
            return box;
        }

        private static Material LoadOrCreateMaterial(string matName, Color baseColor, float smoothness, Color? emission = null)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateTexturedMaterial(string matName, Texture2D tex)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform FindTransformInScene(Scene scene, string targetName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == targetName) return all[i];
                }
            }
            return null;
        }

        private static GameObject FindRootObjectByName(Scene scene, string targetName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == targetName) return roots[i];
            }
            return null;
        }

        private static void RemovePreviousObjects(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name.StartsWith(Prefix))
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static void EnsureFolderExists(string folderPath)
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

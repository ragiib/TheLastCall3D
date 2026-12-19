#if UNITY_EDITOR
using System.IO;
using TheLastCall.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtStep7EffectsAndPost
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string RootName = "Art_Effects";
        private const string VfxTexFolder = "Assets/_Project/Art/Textures/VFX";
        private const string ArtMatFolder = "Assets/_Project/Materials/Art";
        private const string VolumeProfilePath = "Assets/_Project/Materials/House_VolumeProfile.asset";

        [MenuItem("TheLastCall/Art/7 Effects and Post")]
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
                Debug.LogError($"[Art Step 7] Scene not found: '{ScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ApplyEffectsAndPost(scene);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void ApplyEffectsAndPost(Scene scene)
        {
            Directory.CreateDirectory(VfxTexFolder);
            Directory.CreateDirectory(ArtMatFolder);

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }

            ConfigureURPAndSSAO(out bool ssaoConfigured);
            ConfigureVolumeProfile();
            ConfigureFogAndQuality();

            Texture2D rainTex = CreateRainStreakTexture();
            Texture2D dustTex = CreateSoftDotTexture();
            Texture2D shaftTex = CreateShaftGradientTexture();

            Material rainMat = CreateParticleMaterial("Mat_Art_Rain", rainTex, new Color(0.75f, 0.84f, 0.96f, 0.42f), additive: false);
            Material dustMat = CreateParticleMaterial("Mat_Art_Dust", dustTex, new Color(0.88f, 0.86f, 0.78f, 0.25f), additive: true);
            Material shaftMat = CreateShaftMaterial("Mat_Art_MoonShaft", shaftTex, new Color(0.55f, 0.70f, 0.95f, 0.08f));
            Material glassMat = CreateGlassMaterial("Mat_Art_WindowGlass");

            GameObject root = new GameObject(RootName);

            CreateRainSystem(root.transform, rainMat);
            CreateDustMotes(root.transform, "Art_Dust_Hall", new Vector3(-1.0f, 1.5f, 2.5f), new Vector3(4.0f, 2.2f, 4.0f), dustMat);
            CreateDustMotes(root.transform, "Art_Dust_Living", new Vector3(-2.7f, 1.5f, 8.2f), new Vector3(5.0f, 2.2f, 4.5f), dustMat);
            CreateDustMotes(root.transform, "Art_Dust_Kitchen", new Vector3(3.2f, 1.5f, 8.2f), new Vector3(4.0f, 2.2f, 4.0f), dustMat);
            CreateDustMotes(root.transform, "Art_Dust_Landing", new Vector3(-3.8f, 4.7f, 7.8f), new Vector3(3.2f, 2.2f, 3.6f), dustMat);

            // Fake moonlight shafts aligned toward interior at 3 main windows
            CreateMoonShaft(root.transform, "Art_MoonShaft_LivN", new Vector3(-3.0f, 1.15f, 9.6f), new Vector3(32.0f, 0.0f, 0.0f), shaftMat);
            CreateMoonShaft(root.transform, "Art_MoonShaft_LivW", new Vector3(-4.6f, 1.15f, 8.2f), new Vector3(32.0f, 90.0f, 0.0f), shaftMat);
            CreateMoonShaft(root.transform, "Art_MoonShaft_KitE", new Vector3(4.6f, 1.15f, 8.2f), new Vector3(32.0f, -90.0f, 0.0f), shaftMat);

            // Low-alpha dark slightly reflective window glass quads (no colliders)
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFSouth", new Vector3(3.5f, 1.5f, 0.0f), 0.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFNorthLiv", new Vector3(-3.0f, 1.5f, 11.0f), 0.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFNorthKit", new Vector3(3.5f, 1.5f, 11.0f), 0.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFWestLiv", new Vector3(-6.0f, 1.5f, 8.2f), 90.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFEastHall", new Vector3(6.0f, 1.5f, 2.6f), 90.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_GFEastKit", new Vector3(6.0f, 1.5f, 8.2f), 90.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_FFNorthBedA", new Vector3(0.0f, 4.7f, 11.0f), 0.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_FFWestLand", new Vector3(-6.0f, 4.7f, 8.2f), 90.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_FFEastBedB", new Vector3(6.0f, 4.7f, 8.2f), 90.0f, 1.6f, 1.2f, glassMat);
            CreateWindowGlass(root.transform, "Art_WindowGlass_FFSouthBath", new Vector3(4.0f, 4.75f, 0.0f), 0.0f, 1.4f, 1.1f, glassMat);

            Debug.Log($"[Art Step 7] Complete: URP tuned, SSAO configured={ssaoConfigured}, VolumeProfile updated, Rain + Dust + 3 MoonShafts + 10 WindowGlass quads placed.");
        }

        private static void ConfigureURPAndSSAO(out bool ssaoConfigured)
        {
            ssaoConfigured = false;
            RenderPipelineAsset rpAsset = GraphicsSettings.defaultRenderPipeline;
            if (rpAsset == null)
            {
                rpAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            }

            if (rpAsset == null)
            {
                Debug.LogWarning("[Art Step 7] No active URP RenderPipelineAsset found.");
                return;
            }

            SerializedObject so = new SerializedObject(rpAsset);
            SetBool(so, "m_SupportsHDR", true);
            SetInt(so, "m_MSAA", 1);
            SetFloat(so, "m_RenderScale", 1.0f);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_ShadowCascadeCount", 2);
            SetFloat(so, "m_ShadowDistance", 25.0f);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 1024);
            SetBool(so, "m_UseSRPBatcher", true);
            SetBool(so, "m_RequireDepthTexture", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpAsset);

            // Inspect active renderer data for ScreenSpaceAmbientOcclusion
            SerializedProperty listProp = so.FindProperty("m_RendererDataList");
            if (listProp != null && listProp.arraySize > 0)
            {
                Object rendererData = listProp.GetArrayElementAtIndex(0).objectReferenceValue;
                if (rendererData != null)
                {
                    SerializedObject soRenderer = new SerializedObject(rendererData);
                    SerializedProperty features = soRenderer.FindProperty("m_RendererFeatures");
                    if (features != null)
                    {
                        for (int i = 0; i < features.arraySize; i++)
                        {
                            Object feat = features.GetArrayElementAtIndex(i).objectReferenceValue;
                            if (feat != null && feat.GetType().Name == "ScreenSpaceAmbientOcclusion")
                            {
                                SerializedObject soFeat = new SerializedObject(feat);
                                SetBool(soFeat, "m_Active", true);
                                SerializedProperty settings = soFeat.FindProperty("m_Settings");
                                if (settings != null)
                                {
                                    SetFloat(settings, "Radius", 0.3f);
                                    SetFloat(settings, "Intensity", 1.2f);
                                    SetInt(settings, "Samples", 1); // Medium
                                    SetInt(settings, "Source", 1);  // DepthNormals
                                }
                                soFeat.ApplyModifiedPropertiesWithoutUndo();
                                EditorUtility.SetDirty(feat);
                                ssaoConfigured = true;
                                Debug.Log($"[Art Step 7] Updated ScreenSpaceAmbientOcclusion on '{rendererData.name}'.");
                                break;
                            }
                        }
                    }

                    if (!ssaoConfigured)
                    {
                        Debug.LogWarning(
                            $"[Art Step 7] ScreenSpaceAmbientOcclusion not found on '{rendererData.name}'. " +
                            "Add manually: select PC_Renderer.asset > Add Renderer Feature > Screen Space Ambient Occlusion " +
                            "(Radius 0.3, Intensity 1.2, Samples Medium, Source Depth Normals).");
                    }
                }
            }
        }

        private static void ConfigureVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            Vignette vig = GetOrAdd<Vignette>(profile);
            vig.intensity.Override(0.30f);
            vig.smoothness.Override(0.45f);

            FilmGrain grain = GetOrAdd<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.20f);
            grain.response.Override(0.6f);

            ColorAdjustments ca = GetOrAdd<ColorAdjustments>(profile);
            ca.saturation.Override(-20.0f);
            ca.contrast.Override(10.0f);
            ca.postExposure.Override(-0.20f);

            Bloom bloom = GetOrAdd<Bloom>(profile);
            bloom.intensity.Override(0.15f);
            bloom.threshold.Override(1.1f);

            ShadowsMidtonesHighlights smh = GetOrAdd<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(0.90f, 0.96f, 1.03f, 0.0f));

            EditorUtility.SetDirty(profile);
        }

        private static void ConfigureFogAndQuality()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.035f, 0.05f, 0.08f, 1.0f);

            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;
        }

        private static void CreateRainSystem(Transform parent, Material mat)
        {
            GameObject go = new GameObject("Art_Rain");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-1.0f, 12.0f, 2.0f);
            go.AddComponent<RainFollower>();

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = 1500;
            main.startLifetime = 1.0f;
            main.startSpeed = 0.0f;
            main.startSize = 0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;

            var emission = ps.emission;
            emission.rateOverTime = 1200.0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(25.0f, 0.5f, 25.0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 0.8f;
            vel.y = -18.0f;
            vel.z = 0.4f;

            // Kill drops on roofs & ground so no rain falls indoors.
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.lifetimeLoss = 1.0f;
            col.collidesWith = ~0;
            col.quality = ParticleSystemCollisionQuality.Low;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 6.0f;
            psr.velocityScale = 0.04f;
            psr.sharedMaterial = mat;
        }

        private static void CreateDustMotes(Transform parent, string name, Vector3 pos, Vector3 area, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = 40;
            main.startLifetime = 8.0f;
            main.startSpeed = 0.06f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.loop = true;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = 5.0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
        }

        private static void CreateMoonShaft(Transform parent, string name, Vector3 pos, Vector3 euler, Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos;
            quad.transform.rotation = Quaternion.Euler(euler);
            quad.transform.localScale = new Vector3(1.5f, 3.2f, 1.0f);
            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void CreateWindowGlass(Transform parent, string name, Vector3 pos, float yaw, float width, float height, Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(pos, Quaternion.Euler(0.0f, yaw, 0.0f));
            quad.transform.localScale = new Vector3(width, height, 1.0f);
            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Texture2D CreateRainStreakTexture()
        {
            string path = $"{VfxTexFolder}/rain_streak.png";
            Texture2D tex = new Texture2D(16, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                float vy = Mathf.Sin((y / 63.0f) * Mathf.PI);
                for (int x = 0; x < 16; x++)
                {
                    float vx = 1.0f - Mathf.Clamp01(Mathf.Abs(x - 7.5f) / 6.0f);
                    tex.SetPixel(x, y, new Color(1.0f, 1.0f, 1.0f, vx * vx * vy));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D CreateSoftDotTexture()
        {
            string path = $"{VfxTexFolder}/dust_mote.png";
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float a = Mathf.Clamp01(1.0f - Mathf.Sqrt((dx * dx) + (dy * dy)));
                    tex.SetPixel(x, y, new Color(1.0f, 1.0f, 1.0f, a * a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D CreateShaftGradientTexture()
        {
            string path = $"{VfxTexFolder}/moon_shaft.png";
            Texture2D tex = new Texture2D(64, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            {
                float v = y / 127.0f;
                float vert = Mathf.Sin(v * Mathf.PI) * (0.35f + (0.65f * v));
                for (int x = 0; x < 64; x++)
                {
                    float u = Mathf.Abs((x / 63.0f) - 0.5f) * 2.0f;
                    float horiz = Mathf.Clamp01(1.0f - u);
                    tex.SetPixel(x, y, new Color(1.0f, 1.0f, 1.0f, horiz * horiz * vert));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material CreateParticleMaterial(string name, Texture2D tex, Color tint, bool additive)
        {
            string path = $"{ArtMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1.0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (additive && mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2.0f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateShaftMaterial(string name, Texture2D tex, Color tint)
        {
            string path = $"{ArtMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1.0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0.0f); // double-sided
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateGlassMaterial(string name)
        {
            string path = $"{ArtMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1.0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.20f, 0.24f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0.0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing)) return existing;
            T created = profile.Add<T>(true);
            created.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(created, profile);
            return created;
        }

        private static void SetBool(SerializedObject so, string prop, bool value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.boolValue = value;
        }

        private static void SetInt(SerializedObject so, string prop, int value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.intValue = value;
        }

        private static void SetFloat(SerializedObject so, string prop, float value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.floatValue = value;
        }

        private static void SetFloat(SerializedProperty parent, string prop, float value)
        {
            SerializedProperty p = parent.FindPropertyRelative(prop);
            if (p != null) p.floatValue = value;
        }

        private static void SetInt(SerializedProperty parent, string prop, int value)
        {
            SerializedProperty p = parent.FindPropertyRelative(prop);
            if (p != null) p.intValue = value;
        }
    }
}
#endif

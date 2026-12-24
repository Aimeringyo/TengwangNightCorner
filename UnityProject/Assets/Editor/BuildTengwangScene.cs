using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Tengwang.Editor
{
    public static class BuildTengwangScene
    {
        private const string ModelPath = "Assets/Models/TengwangNight_Corner.fbx";
        private const string ScenePath = "Assets/Scenes/TengwangNightCorner.unity";
        private const string MaterialFolder = "Assets/Materials";
        private const string PostShaderPath = "Assets/Shaders/NightPost.shader";
        private const string TextureRoot = "Assets/Textures/PolyHaven";

        private static readonly Dictionary<string, Material> StandardMaterials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material> RimMaterials = new Dictionary<string, Material>();

        [Serializable]
        private class SceneStats
        {
            public string project;
            public string unityVersion;
            public string scenePath;
            public int rendererCount;
            public int meshCount;
            public int triangles;
            public int vertices;
            public int materialCount;
            public int lightCount;
            public int antiAliasing;
            public string anisotropicFiltering;
            public string[] materials;
            public string[] rendererNames;
            public float boundsX;
            public float boundsY;
            public float boundsZ;
            public string screenshotNormal;
            public string screenshotHighlight;
        }

        public static void Build()
        {
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory("Assets/Scenes");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureQualitySettings();
            ConfigureTextureImporters();

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelAsset == null)
            {
                throw new InvalidOperationException("FBX model was not imported: " + ModelPath);
            }

            TrimImportedMaterials(modelAsset);
            CreateMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.21f, 0.27f, 0.39f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.17f, 0.225f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.075f, 0.07f, 0.075f, 1f);
            RenderSettings.ambientIntensity = 0.98f;
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.07f, 0.12f, 1f);
            RenderSettings.fogDensity = 0.0055f;

            GameObject environment = new GameObject("TengwangNightCorner_Environment");
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "TengwangNightCorner_Model";
            model.transform.SetParent(environment.transform, false);
            Debug.Log("TENGWANG_MODEL_IMPORT rotation=" + model.transform.localRotation.eulerAngles +
                      " scale=" + model.transform.localScale + " position=" + model.transform.position);
            model.transform.localPosition = Vector3.zero;
            ApplyMaterials(model);
            ValidatePavilionAssembly(model);

            CreateLights();
            CreateMoonlight();
            CreateReflectionProbe();
            Camera camera = CreateCamera();
            ExhibitHighlightController highlight = environment.AddComponent<ExhibitHighlightController>();
            highlight.toggleKey = KeyCode.Space;
            highlight.heroPrefix = "Mini_";
            highlight.idleIntensity = 0.18f;
            highlight.selectedIntensity = 1.90f;
            highlight.pulseAmount = 0.18f;
            highlight.pulseSpeed = 3.5f;
            highlight.transitionSpeed = 7f;
            highlight.ApplyImmediate(highlight.idleIntensity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            string evidenceDir = Environment.GetEnvironmentVariable("TENGWANG_EVIDENCE_DIR");
            if (string.IsNullOrWhiteSpace(evidenceDir))
            {
                evidenceDir = @"C:\Users\Aimer\Desktop\求职有关\TengwangVR_Project\Evidence\Unity";
            }
            Directory.CreateDirectory(evidenceDir);
            string normalScreenshotPath = Path.Combine(evidenceDir, "TengwangNight_Unity_v0.8_RimIdle.png");
            string highlightScreenshotPath = Path.Combine(evidenceDir, "TengwangNight_Unity_v0.8_RimHighlight.png");
            RenderCamera(camera, normalScreenshotPath, 1200, 900);
            highlight.SetSelectedImmediate(true, highlight.selectedIntensity);
            RenderCamera(camera, highlightScreenshotPath, 1200, 900);
            highlight.SetSelectedImmediate(false, highlight.idleIntensity);

            SceneStats stats = CollectStats(environment, normalScreenshotPath, highlightScreenshotPath);
            string statsPath = Path.Combine(evidenceDir, "unity_scene_stats.json");
            File.WriteAllText(statsPath, JsonUtility.ToJson(stats, true), System.Text.Encoding.UTF8);
            AssetDatabase.Refresh();
            Debug.Log("TENGWANG_BUILD_OK " + statsPath + " triangles=" + stats.triangles + " renderers=" + stats.rendererCount);
        }

        private static void TrimImportedMaterials(GameObject modelAsset)
        {
            foreach (Renderer renderer in modelAsset.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial != null)
                {
                    string cleanName = renderer.sharedMaterial.name.Replace(".001", string.Empty).Trim();
                    if (cleanName != renderer.sharedMaterial.name)
                    {
                        renderer.sharedMaterial.name = cleanName;
                    }
                }
            }
        }

        private static void CreateMaterials()
        {
            StandardMaterials.Clear();
            RimMaterials.Clear();

            CreateStandard("M_StoneFloor", new Color(0.17f, 0.20f, 0.23f), 0.08f, 0.68f);
            CreateStandard("M_StoneBase", new Color(0.31f, 0.33f, 0.35f), 0.02f, 0.55f);
            CreateStandard("M_WallPlaster", new Color(0.10f, 0.145f, 0.17f), 0f, 0.18f);
            CreateStandard("M_WoodDark", new Color(0.16f, 0.07f, 0.045f), 0f, 0.56f);
            CreateStandard("M_WoodRed", new Color(0.32f, 0.075f, 0.05f), 0f, 0.60f);
            CreateStandard("M_RoofTile", new Color(0.065f, 0.16f, 0.18f), 0.15f, 0.58f);
            CreateStandard("M_AntiqueGold", new Color(0.50f, 0.29f, 0.085f), 0.78f, 0.68f);
            CreateStandard("M_ScrollPaper", new Color(0.68f, 0.54f, 0.33f), 0f, 0.24f);
            CreateStandard("M_RugCrimson", new Color(0.25f, 0.035f, 0.04f), 0f, 0.10f);
            CreateStandard("M_NightWindow", new Color(0.035f, 0.055f, 0.095f), 0f, 0.52f,
                new Color(0.10f, 0.20f, 0.34f), 0.46f);
            CreateStandard("M_MoonDisk", new Color(0.82f, 0.86f, 0.90f), 0f, 0.35f,
                new Color(0.58f, 0.76f, 1.0f), 0.78f);
            CreateStandard("M_LanternPaper", new Color(0.54f, 0.29f, 0.19f), 0f, 0.30f,
                new Color(0.82f, 0.38f, 0.20f), 0.52f);
            CreateStandard("M_LanternPaper_Center", new Color(0.68f, 0.40f, 0.26f), 0f, 0.30f,
                new Color(0.96f, 0.48f, 0.26f), 0.88f);

            CreateRim("M_Rim_RedWood", new Color(0.30f, 0.085f, 0.055f), 0.04f, 0.55f, new Color(1.0f, 0.56f, 0.26f), 3.8f, 0.34f);
            CreateRim("M_Rim_Roof", new Color(0.075f, 0.16f, 0.18f), 0.15f, 0.58f, new Color(0.45f, 0.72f, 0.95f), 3.4f, 0.26f);
            CreateRim("M_Rim_Gold", new Color(0.48f, 0.29f, 0.11f), 0.78f, 0.68f, new Color(1.0f, 0.68f, 0.34f), 3.2f, 0.40f);
            ApplyPbrTextures();
        }

        private static void ConfigureTextureImporters()
        {
            string[] assetIds = { "dark_wood", "painted_plaster_wall", "large_floor_tiles_02" };
            string[] maps = { "diff", "nor_gl", "ao", "metallicSmoothness" };
            foreach (string assetId in assetIds)
            {
                foreach (string map in maps)
                {
                    string extension = map == "metallicSmoothness" ? ".png" : ".jpg";
                    string path = TextureRoot + "/" + assetId + "/" + map + extension;
                    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                    {
                        throw new InvalidOperationException("Texture was not imported: " + path);
                    }

                    importer.textureType = map == "nor_gl" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    importer.sRGBTexture = map == "diff";
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.anisoLevel = map == "diff" || map == "nor_gl" ? 16 : 8;
                    importer.maxTextureSize = 1024;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    if (map == "metallicSmoothness")
                    {
                        importer.alphaSource = TextureImporterAlphaSource.FromInput;
                        importer.alphaIsTransparency = false;
                    }
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureQualitySettings()
        {
            int originalLevel = QualitySettings.GetQualityLevel();
            try
            {
                for (int level = 0; level < QualitySettings.names.Length; level++)
                {
                    QualitySettings.SetQualityLevel(level, false);
                    QualitySettings.antiAliasing = 8;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                }
            }
            finally
            {
                QualitySettings.SetQualityLevel(originalLevel, false);
            }
        }

        private static void ApplyPbrTextures()
        {
            ApplyPbrSet("M_WoodDark", "dark_wood", new Color(0.74f, 0.68f, 0.63f), new Vector2(1f, 1f), 0.72f, 0.62f);
            ApplyPbrSet("M_WoodRed", "dark_wood", new Color(0.90f, 0.33f, 0.24f), new Vector2(1f, 1f), 0.72f, 0.62f);
            ApplyPbrSet("M_WallPlaster", "painted_plaster_wall", new Color(0.36f, 0.46f, 0.50f), new Vector2(2.0f, 1.35f), 0.55f, 0.68f);
            ApplyPbrSet("M_StoneFloor", "large_floor_tiles_02", new Color(0.29f, 0.31f, 0.35f), new Vector2(1f, 1f), 0.38f, 0.55f);
        }

        private static void ApplyPbrSet(string materialName, string assetId, Color tint, Vector2 tiling,
            float normalScale, float occlusionStrength)
        {
            Material material = StandardMaterials[materialName];
            string root = TextureRoot + "/" + assetId + "/";
            Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "diff.jpg");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "nor_gl.jpg");
            Texture2D occlusion = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "ao.jpg");
            Texture2D packed = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "metallicSmoothness.png");
            if (diffuse == null || normal == null || occlusion == null || packed == null)
            {
                throw new InvalidOperationException("Missing PBR texture set for " + assetId);
            }

            material.SetColor("_Color", tint);
            material.SetTexture("_MainTex", diffuse);
            material.SetTextureScale("_MainTex", tiling);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", normalScale);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_OcclusionMap", occlusion);
            material.SetFloat("_OcclusionStrength", occlusionStrength);
            material.EnableKeyword("_OCCLUSIONMAP");
            material.SetTexture("_MetallicGlossMap", packed);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_GlossMapScale", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.EnableKeyword("_METALLICGLOSSMAP");
            EditorUtility.SetDirty(material);
        }

        private static void CreateStandard(string materialName, Color baseColor, float metallic, float smoothness,
            Color? emission = null, float emissionIntensity = 0f)
        {
            string path = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_Color", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value * emissionIntensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(material);
            StandardMaterials[materialName] = material;
        }

        private static void CreateRim(string materialName, Color baseColor, float metallic, float smoothness,
            Color rimColor, float rimPower, float rimIntensity)
        {
            string path = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Tengwang/FresnelHighlight");
            if (shader == null)
            {
                throw new InvalidOperationException("FresnelHighlight shader failed to import.");
            }
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_Color", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetColor("_RimColor", rimColor);
            material.SetFloat("_RimPower", rimPower);
            material.SetFloat("_RimIntensity", rimIntensity);
            EditorUtility.SetDirty(material);
            RimMaterials[materialName] = material;
        }

        private static void ApplyMaterials(GameObject model)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                string originalName = renderer.sharedMaterial != null
                    ? renderer.sharedMaterial.name.Replace(".001", string.Empty).Trim()
                    : string.Empty;
                bool isHero = renderer.gameObject.name.StartsWith("Mini_", StringComparison.Ordinal);

                Material chosen;
                if (renderer.gameObject.name == "Lantern_Back_Paper")
                {
                    chosen = StandardMaterials["M_LanternPaper_Center"];
                }
                else if (isHero && originalName == "M_WoodRed")
                {
                    chosen = RimMaterials["M_Rim_RedWood"];
                }
                else if (isHero && originalName == "M_RoofTile")
                {
                    chosen = RimMaterials["M_Rim_Roof"];
                }
                else if (isHero && originalName == "M_AntiqueGold")
                {
                    chosen = RimMaterials["M_Rim_Gold"];
                }
                else if (StandardMaterials.TryGetValue(originalName, out Material standardMaterial))
                {
                    chosen = standardMaterial;
                }
                else
                {
                    chosen = StandardMaterials["M_WoodDark"];
                    Debug.LogWarning("Unmapped FBX material on " + renderer.name + ": " + originalName);
                }

                renderer.sharedMaterial = chosen;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    StaticEditorFlags.ContributeGI |
                    StaticEditorFlags.OccluderStatic |
                    StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.ReflectionProbeStatic);
            }
        }

        private static void ValidatePavilionAssembly(GameObject model)
        {
            Transform exhibit = model.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Exhibit_PavilionAssembly");
            Transform tower = model.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Tower_Miniature");
            if (exhibit == null || tower == null)
            {
                throw new InvalidOperationException(
                    "Exhibit/Tower group is missing after FBX import. exhibit=" + (exhibit != null) + " tower=" + (tower != null));
            }
            if (!tower.IsChildOf(exhibit))
            {
                throw new InvalidOperationException("Tower_Miniature must be a child of Exhibit_PavilionAssembly.");
            }

            string[] exhibitParts = { "Plinth_Base", "Plinth_Cap" };
            foreach (string partName in exhibitParts)
            {
                Transform part = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == partName);
                if (part == null || !part.IsChildOf(exhibit))
                {
                    throw new InvalidOperationException("Plinth part is not linked to Exhibit_PavilionAssembly: " + partName);
                }
            }

            string[] towerParts =
            {
                "Pavilion_Base",
                "Mini_Tier1_Body", "Mini_Tier1_Roof",
                "Mini_Tier2_Body", "Mini_Tier2_Roof",
                "Mini_Tier3_Body", "Mini_Tier3_Roof",
                "Mini_FinialBase", "Mini_Finial"
            };
            foreach (string partName in towerParts)
            {
                Transform part = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == partName);
                if (part == null || !part.IsChildOf(tower))
                {
                    throw new InvalidOperationException("Tower part is not linked to Tower_Miniature: " + partName);
                }
            }

            string[] lanternGroups = { "Lantern_Left_Group", "Lantern_Right_Group", "Lantern_Back_Group" };
            foreach (string groupName in lanternGroups)
            {
                Transform group = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == groupName);
                if (group == null || group.childCount < 5)
                {
                    throw new InvalidOperationException("Lantern group is missing or incomplete: " + groupName);
                }
            }

            Debug.Log("TENGWANG_TOWER_LINKS_OK towerChildren=" + tower.childCount +
                      " exhibitChildren=" + exhibit.childCount + " validatedTowerParts=" + towerParts.Length);
        }

        private static void CreateLights()
        {
            GameObject lights = new GameObject("Lighting");

            AddPoint(lights.transform, "Lantern_Left_Warm", new Vector3(-1.18f, 2.15f, 0.42f),
                new Color(1.0f, 0.64f, 0.42f), 0.30f, 2.15f, LightShadows.Soft);
            AddPoint(lights.transform, "Lantern_Right_Warm", new Vector3(1.18f, 2.15f, 0.42f),
                new Color(1.0f, 0.64f, 0.42f), 0.30f, 2.15f, LightShadows.Soft);
            AddPoint(lights.transform, "Lantern_Back_Warm", new Vector3(0f, 2.31f, -0.92f),
                new Color(1.0f, 0.68f, 0.46f), 0.46f, 2.75f, LightShadows.None);

            AddPoint(lights.transform, "Key_Warm", new Vector3(-2.15f, 3.05f, 2.45f),
                new Color(1.0f, 0.88f, 0.76f), 2.08f, 10.0f, LightShadows.Soft);
            AddPoint(lights.transform, "Fill_Cool", new Vector3(2.35f, 2.45f, 1.15f),
                new Color(0.68f, 0.79f, 1.0f), 1.62f, 9.0f, LightShadows.None);

            GameObject accentObject = new GameObject("Accent_Pavilion");
            accentObject.transform.SetParent(lights.transform, false);
            accentObject.transform.position = new Vector3(0f, 2.48f, -0.82f);
            accentObject.transform.LookAt(new Vector3(0f, 1.0f, -0.35f));
            Light accent = accentObject.AddComponent<Light>();
            accent.type = LightType.Spot;
            accent.color = new Color(1.0f, 0.80f, 0.60f);
            accent.intensity = 1.45f;
            accent.range = 6.5f;
            accent.spotAngle = 42f;
            accent.innerSpotAngle = 18f;
            accent.shadows = LightShadows.Soft;
            accent.shadowStrength = 0.46f;
        }

        private static Light AddPoint(Transform parent, string name, Vector3 position, Color color,
            float intensity, float range, LightShadows shadows)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            if (shadows != LightShadows.None)
            {
                light.shadowStrength = 0.44f;
                light.shadowBias = 0.03f;
                light.shadowNormalBias = 0.25f;
            }
            return light;
        }

        private static void CreateMoonlight()
        {
            GameObject moonObject = new GameObject("Moonlight_SoftDirectional");
            moonObject.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            Light moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.64f, 0.78f, 1.0f);
            moon.intensity = 0.38f;
            moon.shadows = LightShadows.None;
        }

        private static void CreateReflectionProbe()
        {
            GameObject probeObject = new GameObject("ReflectionProbe_Exhibition");
            probeObject.transform.position = new Vector3(0f, 1.35f, -0.20f);
            ReflectionProbe probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 128;
            probe.hdr = true;
            probe.size = new Vector3(8f, 6f, 8f);
            probe.intensity = 0.48f;
            probe.boxProjection = true;
            probe.RenderProbe();
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1.92f, 4.85f);
            camera.transform.rotation = Quaternion.LookRotation(
                new Vector3(0f, 1.24f, -0.48f) - camera.transform.position,
                Vector3.up);
            camera.fieldOfView = 39.1f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.006f, 0.012f, 0.025f, 1f);
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.renderingPath = RenderingPath.Forward;

            cameraObject.AddComponent<AudioListener>();
            NightPostFX post = cameraObject.AddComponent<NightPostFX>();
            post.shader = AssetDatabase.LoadAssetAtPath<Shader>(PostShaderPath);
            post.vignette = 0.36f;
            post.contrast = 1.0f;
            post.saturation = 0.94f;
            post.exposure = 1.13f;
            post.glowThreshold = 0.96f;
            post.glowIntensity = 0.18f;
            post.warmTint = new Color(1.006f, 0.996f, 0.98f, 1f);
            post.coolTint = new Color(0.985f, 0.995f, 1.015f, 1f);
            return camera;
        }

        private static void RenderCamera(Camera camera, string outputPath, int width, int height)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 8,
                useMipMap = false,
                autoGenerateMips = false
            };
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            camera.targetTexture = rt;
            camera.Render();

            RenderTexture.active = rt;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            byte[] bytes = texture.EncodeToPNG();
            File.WriteAllBytes(outputPath, bytes);

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            UnityEngine.Object.DestroyImmediate(texture);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }

        private static SceneStats CollectStats(GameObject environment, string normalScreenshotPath, string highlightScreenshotPath)
        {
            Renderer[] renderers = environment.GetComponentsInChildren<Renderer>(true);
            MeshFilter[] meshFilters = environment.GetComponentsInChildren<MeshFilter>(true);
            int triangles = 0;
            int vertices = 0;
            foreach (MeshFilter filter in meshFilters)
            {
                if (filter.sharedMesh == null) continue;
                triangles += filter.sharedMesh.triangles.Length / 3;
                vertices += filter.sharedMesh.vertexCount;
            }

            Bounds bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return new SceneStats
            {
                project = "Tengwang Pavilion Night VR Exhibition Corner - Unity v0.8 Z-Fighting Fix + MSAA8 + AF16",
                unityVersion = Application.unityVersion,
                scenePath = ScenePath,
                rendererCount = renderers.Length,
                meshCount = meshFilters.Length,
                triangles = triangles,
                vertices = vertices,
                materialCount = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count(),
                lightCount = UnityEngine.Object.FindObjectsOfType<Light>().Length,
                antiAliasing = QualitySettings.antiAliasing,
                anisotropicFiltering = QualitySettings.anisotropicFiltering.ToString(),
                materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null)
                    .Select(m => m.name).Distinct().OrderBy(n => n).ToArray(),
                rendererNames = renderers.Select(r => r.name).OrderBy(n => n).ToArray(),
                boundsX = bounds.size.x,
                boundsY = bounds.size.y,
                boundsZ = bounds.size.z,
                screenshotNormal = normalScreenshotPath,
                screenshotHighlight = highlightScreenshotPath
            };
        }
    }
}

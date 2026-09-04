using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M8EnvironmentAssetBuilder
    {
        public const string ArtRoot = "Assets/Game/Art/M8";
        public const string ModelRoot = ArtRoot + "/Models";
        public const string PrefabRoot = ArtRoot + "/Prefabs";
        public const string TextureRoot = ArtRoot + "/Textures";
        public const string MaterialRoot = ArtRoot + "/Materials";
        public const string ProfileRoot = "Assets/Game/Resources/Environment/M8";
        public const string ProfilePath = ProfileRoot + "/EchoVault_M8_Environment.asset";
        public const string GalleryPath = "Assets/Game/Scenes/M8_EnvironmentGallery.unity";

        private const int TextureSize = 256;

        private static readonly string[] ModelNames =
        {
            "WallServicePanel",
            "WallLight",
            "PipeRack",
            "ServiceConsole",
            "SupplyRack",
            "FloorCircuit",
            "FloorHazard"
        };

        private static readonly string[] SharedMaterialNames =
        {
            "M4_Titanium",
            "M4_Armor",
            "M4_Ceramic",
            "M4_Rubber",
            "M4_Brass",
            "M4_Caution",
            "M4_Emit_Cyan",
            "M4_Emit_Amber",
            "M4_Emit_White"
        };

        [Serializable]
        private sealed class ImportEntry
        {
            public string asset;
            public Vector3 boundsSize;
            public int triangles;
            public int meshCount;
            public int rendererCount;
            public int colliderCount;
            public string[] materials;
            public string[] materialAssets;
        }

        [Serializable]
        private sealed class ImportReport
        {
            public string unityVersion;
            public string profile;
            public ImportEntry[] assets;
            public int totalTriangles;
            public int totalRenderers;
        }

        // 저장하지 않은 Scene을 확인한 뒤 M8 표면·Prefab·프로필과 별도 갤러리를 생성합니다.
        [MenuItem("Tools/Echo Vault/M8 Environment Art 생성")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        // Blender FBX를 가져와 URP 표면, 시각 전용 Variant, 배치 프로필과 검수 Scene을 재현합니다.
        public static void Build()
        {
            Directory.CreateDirectory(ModelRoot);
            Directory.CreateDirectory(PrefabRoot);
            Directory.CreateDirectory(TextureRoot);
            Directory.CreateDirectory(MaterialRoot);
            Directory.CreateDirectory(ProfileRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Dictionary<string, Material> sharedMaterials = LoadSharedMaterials();
            Dictionary<string, Texture2D> textures = CreateSurfaceTextures();
            Material floorMaterial = CreateSurfaceMaterial(
                "M8_FloorSurface",
                textures["FloorAlbedo"],
                textures["FloorNormal"],
                0.72f,
                0.34f);
            Material wallMaterial = CreateSurfaceMaterial(
                "M8_WallSurface",
                textures["WallAlbedo"],
                textures["WallNormal"],
                0.64f,
                0.29f);

            var prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            for (int index = 0; index < ModelNames.Length; index++)
            {
                string modelName = ModelNames[index];
                string modelPath = ModelRoot + "/" + modelName + ".fbx";
                ConfigureModelImport(modelPath, sharedMaterials);
                prefabs.Add(modelName, BuildVariant(modelName, modelPath));
            }

            EchoVaultEnvironmentArtProfile profile = CreateProfile(floorMaterial, wallMaterial, prefabs);
            WriteImportReport(prefabs);
            CreateGallery(profile, prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log("[M8-ASSETS] PASS seven modular FBX assets, two tiled URP surfaces, collider-free variants and deterministic profile.");
        }

        // 현재 M8 Unity 갤러리를 RenderTexture로 렌더링해 E: 검증 폴더에 PNG 증거를 저장합니다.
        public static void CaptureGallery()
        {
            string outputPath = Environment.GetEnvironmentVariable("CODEX_M8_CAPTURE_PATH");
            if (string.IsNullOrWhiteSpace(outputPath))
                outputPath = "E:/CodexValidation/EchoVaultM8/M8_UnityGallery.png";
            string fullPath = Path.GetFullPath(outputPath);
            if (!fullPath.StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("M8 validation capture must remain on E:.");
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            Scene scene = EditorSceneManager.OpenScene(GalleryPath, OpenSceneMode.Single);
            Camera camera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(candidate => candidate.name == "M8 Gallery Camera");
            if (camera == null)
                throw new InvalidOperationException("M8 gallery camera is missing.");

            var renderTexture = new RenderTexture(1440, 900, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                image.ReadPixels(new Rect(0f, 0f, 1440f, 900f), 0, 0);
                image.Apply();
                File.WriteAllBytes(fullPath, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
            Debug.Log("[M8-CAPTURE] PASS " + fullPath);
        }

        // M4 영웅 자산과 동일한 재질 슬롯을 찾아 환경 키트의 시각 언어를 공유합니다.
        private static Dictionary<string, Material> LoadSharedMaterials()
        {
            var result = new Dictionary<string, Material>(StringComparer.Ordinal);
            for (int index = 0; index < SharedMaterialNames.Length; index++)
            {
                string name = SharedMaterialNames[index];
                Material material = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Game/Art/M4/Materials/" + name + ".mat");
                if (material == null)
                    throw new InvalidOperationException("M8 requires shared M4 material: " + name);
                result.Add(name, material);
            }
            return result;
        }

        // 3m 셀마다 반복되는 바닥·벽 Albedo와 Normal 텍스처를 결정적 픽셀 규칙으로 생성합니다.
        private static Dictionary<string, Texture2D> CreateSurfaceTextures()
        {
            var result = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            CreateSurfacePixels(true, out Color32[] floorAlbedo, out Color32[] floorNormal);
            CreateSurfacePixels(false, out Color32[] wallAlbedo, out Color32[] wallNormal);
            result.Add("FloorAlbedo", WriteTexture("M8_Floor_Albedo", floorAlbedo, false));
            result.Add("FloorNormal", WriteTexture("M8_Floor_Normal", floorNormal, true));
            result.Add("WallAlbedo", WriteTexture("M8_Wall_Albedo", wallAlbedo, false));
            result.Add("WallNormal", WriteTexture("M8_Wall_Normal", wallNormal, true));
            return result;
        }

        // 패널 홈·베벨·체결부와 미세 노이즈를 Albedo/Normal 픽셀 배열로 계산합니다.
        private static void CreateSurfacePixels(bool floor, out Color32[] albedo, out Color32[] normal)
        {
            var height = new float[TextureSize * TextureSize];
            albedo = new Color32[height.Length];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    int index = y * TextureSize + x;
                    int edge = Mathf.Min(Mathf.Min(x, TextureSize - 1 - x), Mathf.Min(y, TextureSize - 1 - y));
                    bool seam = edge < (floor ? 5 : 4);
                    bool bevel = edge >= (floor ? 5 : 4) && edge < (floor ? 11 : 9);
                    bool secondary = floor
                        ? Mathf.Abs(x - TextureSize / 2) < 2 || Mathf.Abs(y - TextureSize / 2) < 2
                        : Mathf.Abs(x - TextureSize / 2) < 3 || Mathf.Abs(y - 82) < 4 || Mathf.Abs(y - 184) < 4;
                    bool fastener = IsFastenerPixel(x, y, floor);
                    float noise = StableNoise(x, y) * (floor ? 0.020f : 0.014f);
                    Color baseColor = floor
                        ? new Color(0.055f, 0.095f, 0.145f)
                        : new Color(0.030f, 0.062f, 0.102f);
                    if (seam) baseColor *= 0.30f;
                    else if (bevel) baseColor *= 1.36f;
                    else if (secondary) baseColor *= 0.56f;
                    if (fastener) baseColor = new Color(0.34f, 0.45f, 0.54f);
                    baseColor += new Color(noise, noise * 1.1f, noise * 1.25f);
                    albedo[index] = baseColor;
                    height[index] = seam ? 0.08f : bevel ? 0.72f : secondary ? 0.38f : fastener ? 0.95f : 0.58f + noise;
                }
            }

            normal = new Color32[height.Length];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float left = height[y * TextureSize + (x + TextureSize - 1) % TextureSize];
                    float right = height[y * TextureSize + (x + 1) % TextureSize];
                    float down = height[((y + TextureSize - 1) % TextureSize) * TextureSize + x];
                    float up = height[((y + 1) % TextureSize) * TextureSize + x];
                    Vector3 direction = new Vector3((left - right) * 2.8f, (down - up) * 2.8f, 1f).normalized;
                    normal[y * TextureSize + x] = new Color(
                        direction.x * 0.5f + 0.5f,
                        direction.y * 0.5f + 0.5f,
                        direction.z * 0.5f + 0.5f,
                        1f);
                }
            }
        }

        // 바닥과 벽 패턴의 네 모서리에 작은 금속 체결부를 반복 배치합니다.
        private static bool IsFastenerPixel(int x, int y, bool floor)
        {
            int margin = floor ? 24 : 18;
            int radius = floor ? 4 : 3;
            int nearX = x < TextureSize / 2 ? margin : TextureSize - 1 - margin;
            int nearY = y < TextureSize / 2 ? margin : TextureSize - 1 - margin;
            int dx = x - nearX;
            int dy = y - nearY;
            return dx * dx + dy * dy <= radius * radius;
        }

        // 좌표 해시로 타일 경계가 끊기지 않는 작은 표면 색 변화 값을 만듭니다.
        private static float StableNoise(int x, int y)
        {
            unchecked
            {
                uint value = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ 0x9e3779b9u;
                value ^= value << 13;
                value ^= value >> 17;
                value ^= value << 5;
                return (value & 0xffffu) / 65535f - 0.5f;
            }
        }

        // PNG를 갱신하고 용도별 TextureImporter 설정을 적용한 Unity Texture를 반환합니다.
        private static Texture2D WriteTexture(string assetName, Color32[] pixels, bool normalMap)
        {
            string path = TextureRoot + "/" + assetName + ".png";
            var source = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, normalMap);
            source.SetPixels32(pixels);
            source.Apply(false, false);
            File.WriteAllBytes(path, source.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("M8 texture importer is missing: " + path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // 기존 GUID를 유지하며 반복 타일용 저비용 URP Simple Lit 표면 재질을 생성하거나 갱신합니다.
        private static Material CreateSurfaceMaterial(
            string materialName,
            Texture2D albedo,
            Texture2D normal,
            float reflectivity,
            float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Simple Lit shader is required for M8.");
            string path = MaterialRoot + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.82f);
            material.SetColor(
                "_SpecColor",
                Color.Lerp(new Color(0.08f, 0.1f, 0.13f), new Color(0.38f, 0.46f, 0.54f), reflectivity));
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_NORMALMAP");
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.DisableKeyword("_SPECGLOSSMAP");
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            return material;
        }

        // FBX 단위·정적 메시·접선과 M4 PBR 슬롯 remap을 환경 자산 전체에 고정합니다.
        private static void ConfigureModelImport(string modelPath, IReadOnlyDictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Reviewed M8 FBX is missing: " + modelPath);
            importer.globalScale = 1f;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.addCollider = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (KeyValuePair<string, Material> entry in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), entry.Key), entry.Value);
            importer.SaveAndReimport();
        }

        // Model Prefab 연결을 보존하는 Collider 없는 환경 시각 Variant를 생성합니다.
        private static GameObject BuildVariant(string modelName, string modelPath)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new InvalidOperationException("M8 FBX did not import as a model: " + modelPath);
            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            try
            {
                instance.name = "M8_" + modelName;
                Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
                for (int index = 0; index < colliders.Length; index++)
                    UnityEngine.Object.DestroyImmediate(colliders[index]);
                string path = PrefabRoot + "/M8_" + modelName + ".prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
                if (prefab == null || PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.Variant)
                    throw new InvalidOperationException("M8 delivery must retain a Model Prefab Variant: " + modelName);
                return prefab;
            }
            finally
            {
                if (instance != null)
                    UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        // 7종 Variant를 벽·가장자리·바닥 가중치와 함께 단일 런타임 프로필에 연결합니다.
        private static EchoVaultEnvironmentArtProfile CreateProfile(
            Material floorMaterial,
            Material wallMaterial,
            IReadOnlyDictionary<string, GameObject> prefabs)
        {
            EchoVaultEnvironmentArtProfile profile =
                AssetDatabase.LoadAssetAtPath<EchoVaultEnvironmentArtProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<EchoVaultEnvironmentArtProfile>();
                profile.name = "EchoVault_M8_Environment";
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            var variants = new[]
            {
                CreateVariant("wall-service-panel", EchoVaultDecorationPlacement.Wall, prefabs["WallServicePanel"], 1.1f, 0.96f, 1.02f),
                CreateVariant("wall-light", EchoVaultDecorationPlacement.Wall, prefabs["WallLight"], 0.85f, 0.96f, 1.03f),
                CreateVariant("pipe-rack", EchoVaultDecorationPlacement.Wall, prefabs["PipeRack"], 1.0f, 0.95f, 1.02f),
                CreateVariant("service-console", EchoVaultDecorationPlacement.RoomEdge, prefabs["ServiceConsole"], 1f, 0.92f, 1.02f),
                CreateVariant("supply-rack", EchoVaultDecorationPlacement.RoomEdge, prefabs["SupplyRack"], 0.85f, 0.92f, 1.0f),
                CreateVariant("floor-circuit", EchoVaultDecorationPlacement.FloorInset, prefabs["FloorCircuit"], 1f, 0.90f, 1.06f),
                CreateVariant("floor-hazard", EchoVaultDecorationPlacement.FloorInset, prefabs["FloorHazard"], 0.8f, 0.90f, 1.04f)
            };
            profile.Configure(1, floorMaterial, wallMaterial, 0.28f, 0.13f, 0.08f, 1, 180, variants);
            profile.ValidateOrThrow();
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // 직렬화 가능한 Variant 항목을 일관된 ID, 역할, 가중치와 배율로 만듭니다.
        private static EchoVaultDecorationVariant CreateVariant(
            string id,
            EchoVaultDecorationPlacement placement,
            GameObject prefab,
            float weight,
            float minimumScale,
            float maximumScale)
        {
            var variant = new EchoVaultDecorationVariant();
            variant.Configure(id, placement, prefab, weight, new Vector2(minimumScale, maximumScale));
            return variant;
        }

        // Unity가 실제 가져온 치수·폴리곤·Renderer·재질·Collider 증거를 JSON으로 기록합니다.
        private static void WriteImportReport(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            var entries = new List<ImportEntry>();
            int totalTriangles = 0;
            int totalRenderers = 0;
            foreach (string modelName in ModelNames)
            {
                GameObject instance = UnityEngine.Object.Instantiate(prefabs[modelName]);
                try
                {
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                    Bounds bounds = renderers[0].bounds;
                    for (int index = 1; index < renderers.Length; index++)
                        bounds.Encapsulate(renderers[index].bounds);
                    int triangles = 0;
                    foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
                        for (int submesh = 0; submesh < filter.sharedMesh.subMeshCount; submesh++)
                            triangles += (int)filter.sharedMesh.GetIndexCount(submesh) / 3;
                    string[] materials = renderers
                        .SelectMany(renderer => renderer.sharedMaterials)
                        .Where(material => material != null)
                        .Select(material => material.name)
                        .Distinct(StringComparer.Ordinal)
                        .OrderBy(name => name, StringComparer.Ordinal)
                        .ToArray();
                    string[] materialAssets = renderers
                        .SelectMany(renderer => renderer.sharedMaterials)
                        .Where(material => material != null)
                        .Distinct()
                        .OrderBy(material => material.name, StringComparer.Ordinal)
                        .Select(material => material.name + "=" + AssetDatabase.GetAssetPath(material))
                        .ToArray();
                    entries.Add(new ImportEntry
                    {
                        asset = modelName,
                        boundsSize = bounds.size,
                        triangles = triangles,
                        meshCount = instance.GetComponentsInChildren<MeshFilter>(true).Length,
                        rendererCount = renderers.Length,
                        colliderCount = instance.GetComponentsInChildren<Collider>(true).Length,
                        materials = materials,
                        materialAssets = materialAssets
                    });
                    totalTriangles += triangles;
                    totalRenderers += renderers.Length;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            var report = new ImportReport
            {
                unityVersion = Application.unityVersion,
                profile = ProfilePath,
                assets = entries.ToArray(),
                totalTriangles = totalTriangles,
                totalRenderers = totalRenderers
            };
            string path = ArtRoot + "/unity-import-report.json";
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        // 실제 Unity Prefab과 M8 표면 재질을 대표 탑다운 시점에서 비교할 별도 갤러리를 만듭니다.
        private static void CreateGallery(
            EchoVaultEnvironmentArtProfile profile,
            IReadOnlyDictionary<string, GameObject> prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateGalleryCube("Gallery Floor", new Vector3(0f, -0.12f, 0f), new Vector3(15f, 0.22f, 10f), profile.FloorMaterial);
            CreateGalleryCube("Gallery Back Wall", new Vector3(0f, 1.5f, 3.25f), new Vector3(14f, 3f, 0.18f), profile.WallMaterial);
            PlaceGalleryPrefab(prefabs["WallServicePanel"], new Vector3(-4.4f, 0f, 3.45f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["WallLight"], new Vector3(0f, 0f, 3.45f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["PipeRack"], new Vector3(4.4f, 0f, 3.45f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["ServiceConsole"], new Vector3(-4.2f, 0f, 0.2f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["SupplyRack"], new Vector3(-1.2f, 0f, 0.2f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["FloorCircuit"], new Vector3(2.0f, 0.018f, -0.2f), Quaternion.identity);
            PlaceGalleryPrefab(prefabs["FloorHazard"], new Vector3(5.0f, 0.018f, -0.2f), Quaternion.identity);

            GameObject cameraObject = new GameObject("M8 Gallery Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7.1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.016f, 0.03f);
            camera.transform.position = new Vector3(0.4f, 11.5f, 10.5f);
            camera.transform.LookAt(new Vector3(0.4f, 0.9f, 1.2f));
            cameraObject.AddComponent<AudioListener>();

            Light key = new GameObject("M8 Gallery Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.95f, 0.97f, 1f);
            key.intensity = 1.05f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            Light rim = new GameObject("M8 Gallery Rim").AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.45f, 0.72f, 1f);
            rim.intensity = 0.28f;
            rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(38f, 145f, 0f);
            CreateGalleryPointLight(
                "M8 Gallery Front Fill",
                new Vector3(-4.5f, 5.5f, 6.5f),
                new Color(0.86f, 0.93f, 1f),
                4.5f);
            CreateGalleryPointLight(
                "M8 Gallery Side Fill",
                new Vector3(5.5f, 4f, 1f),
                new Color(0.55f, 0.76f, 1f),
                3.2f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.29f, 0.36f);
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.12f;
            if (!EditorSceneManager.SaveScene(scene, GalleryPath))
                throw new InvalidOperationException("M8 environment gallery could not be saved.");
        }

        // 갤러리의 바닥·뒷벽 Cube를 시각 전용으로 만들고 지정 M8 재질을 적용합니다.
        private static void CreateGalleryCube(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
        }

        // 검수 Scene에 Model Prefab Variant 인스턴스를 지정 위치·방향으로 배치합니다.
        private static void PlaceGalleryPrefab(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            instance.transform.SetPositionAndRotation(position, rotation);
        }

        // 실제 게임 재질을 변경하지 않고 Unity 갤러리의 어두운 비발광 몸체만 읽히게 하는 중립 점광원을 만듭니다.
        private static void CreateGalleryPointLight(
            string name,
            Vector3 position,
            Color color,
            float intensity)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 24f;
            light.shadows = LightShadows.None;
            light.transform.position = position;
        }
    }
}

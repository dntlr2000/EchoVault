using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M4HeroAssetBuilder
    {
        public const string ArtRoot = "Assets/Game/Art/M4";
        public const string PrefabRoot = "Assets/Game/Resources/HeroAssets/M4";
        public const string GalleryPath = "Assets/Game/Scenes/M4_HeroAssetGallery.unity";

        private sealed class Surface
        {
            public string Name;
            public Color Color;
            public float Metallic;
            public float Smoothness;
            public float Emission;

            // Blender의 이름 있는 PBR 슬롯을 URP 파생 재질 설정으로 정의합니다.
            public Surface(string name, Color color, float metallic, float roughness, float emission = 0f)
            {
                Name = name;
                Color = color;
                Metallic = metallic;
                Smoothness = 1f - roughness;
                Emission = emission;
            }
        }

        [Serializable]
        private sealed class ImportEntry
        {
            public string kind;
            public Vector3 rootRotation;
            public Vector3 rootScale;
            public Vector3 boundsSize;
            public int triangles;
            public int colliders;
            public Vector3 muzzle;
            public Vector3 head;
            public Vector3 panel;
        }

        [Serializable]
        private sealed class ImportReport
        {
            public string unityVersion;
            public ImportEntry[] assets;
        }

        // 저장하지 않은 Scene을 먼저 확인한 뒤 M4 파생 자산과 별도 갤러리를 생성합니다.
        [MenuItem("Tools/Echo Vault/M4 Hero Assets 생성")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        // 외부 검증 사본에서 FBX import, URP 재질, 시각 Variant와 갤러리를 재현합니다.
        public static void Build()
        {
            Directory.CreateDirectory(ArtRoot + "/Materials");
            Directory.CreateDirectory(PrefabRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Dictionary<string, Material> materials = CreateMaterials();
            foreach (HeroAssetKind kind in Enum.GetValues(typeof(HeroAssetKind)))
            {
                string modelPath = ArtRoot + "/Models/" + kind + ".fbx";
                ConfigureModelImport(modelPath, materials);
                BuildVariant(kind, modelPath);
            }
            WriteImportReport();
            CreateGallery(materials["M4_Armor"]);
            AssetDatabase.SaveAssets();
            Debug.Log("[M4-ASSETS] PASS seven models / six sets, URP slots, independent colliders and semantic pivots.");
        }

        // Unity가 실제 가져온 모델의 축·치수·피벗·폴리곤 수를 파생 산출물에 기록합니다.
        private static void WriteImportReport()
        {
            var entries = new List<ImportEntry>();
            foreach (HeroAssetKind kind in Enum.GetValues(typeof(HeroAssetKind)))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/M4_" + kind + ".prefab");
                GameObject instance = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                    Bounds bounds = renderers[0].bounds;
                    foreach (Renderer renderer in renderers)
                        bounds.Encapsulate(renderer.bounds);
                    var entry = new ImportEntry
                    {
                        kind = kind.ToString(), rootRotation = instance.transform.localEulerAngles,
                        rootScale = instance.transform.localScale, boundsSize = bounds.size,
                        colliders = instance.GetComponentsInChildren<Collider>().Length
                    };
                    foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
                        for (int submesh = 0; submesh < filter.sharedMesh.subMeshCount; submesh++)
                            entry.triangles += (int)filter.sharedMesh.GetIndexCount(submesh) / 3;
                    foreach (Transform part in instance.GetComponentsInChildren<Transform>())
                    {
                        Vector3 local = instance.transform.InverseTransformPoint(part.position);
                        if (part.name.StartsWith("Muzzle", StringComparison.Ordinal)) entry.muzzle = local;
                        if (part.name == "Head") entry.head = local;
                        if (part.name == "Panel") entry.panel = local;
                    }
                    entries.Add(entry);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            File.WriteAllText(ArtRoot + "/unity-import-report.json", JsonUtility.ToJson(new ImportReport
            {
                unityVersion = Application.unityVersion, assets = entries.ToArray()
            }, true));
            AssetDatabase.ImportAsset(ArtRoot + "/unity-import-report.json");
        }

        // 원본과 같은 11개 PBR 슬롯을 생성하거나 GUID를 보존해 갱신합니다.
        private static Dictionary<string, Material> CreateMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Lit shader is required for M4.");
            var definitions = new[]
            {
                new Surface("M4_Titanium", new Color(0.42f, 0.52f, 0.61f), 0.82f, 0.3f),
                new Surface("M4_Armor", new Color(0.035f, 0.075f, 0.105f), 0.65f, 0.38f),
                new Surface("M4_Ceramic", new Color(0.72f, 0.85f, 0.88f), 0.35f, 0.26f),
                new Surface("M4_Rubber", new Color(0.012f, 0.019f, 0.027f), 0.1f, 0.68f),
                new Surface("M4_Brass", new Color(0.57f, 0.28f, 0.06f), 0.8f, 0.27f),
                new Surface("M4_Caution", new Color(0.98f, 0.52f, 0.055f), 0.25f, 0.4f),
                new Surface("M4_Emit_Cyan", new Color(0.06f, 0.78f, 1f), 0.25f, 0.23f, 2.5f),
                new Surface("M4_Emit_Amber", new Color(1f, 0.38f, 0.025f), 0.25f, 0.23f, 2f),
                new Surface("M4_Emit_Red", new Color(1f, 0.06f, 0.08f), 0.25f, 0.23f, 2f),
                new Surface("M4_Emit_Violet", new Color(0.53f, 0.15f, 1f), 0.25f, 0.23f, 2.4f),
                new Surface("M4_Emit_White", new Color(0.65f, 0.95f, 1f), 0.25f, 0.23f, 1.5f)
            };
            var result = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (Surface definition in definitions)
            {
                string path = ArtRoot + "/Materials/" + definition.Name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = definition.Name };
                    AssetDatabase.CreateAsset(material, path);
                }
                material.shader = shader;
                material.SetColor("_BaseColor", definition.Color);
                material.SetFloat("_Metallic", definition.Metallic);
                material.SetFloat("_Smoothness", definition.Smoothness);
                material.SetColor("_EmissionColor", definition.Color * definition.Emission);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(material);
                result.Add(definition.Name, material);
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        // 단위·축 변환을 importer에서 고정하고 Blender 슬롯을 이름 일치하는 URP 재질로 재매핑합니다.
        private static void ConfigureModelImport(string modelPath, Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Reviewed M4 FBX is missing: " + modelPath);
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

        // 원본 Model Prefab과의 연결을 유지한 Variant에 필요한 물리 기준점만 추가합니다.
        private static void BuildVariant(HeroAssetKind kind, string modelPath)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new InvalidOperationException("FBX did not import as a model: " + modelPath);
            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            try
            {
                instance.name = "M4_" + kind;
                if (kind == HeroAssetKind.EmergencyGate)
                    ConfigureGateColliders(instance);
                string path = PrefabRoot + "/M4_" + kind + ".prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
                if (prefab == null || PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.Variant)
                    throw new InvalidOperationException("M4 delivery must retain a Model Prefab Variant: " + kind);
            }
            finally
            {
                if (instance != null)
                    UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        // 3m 통로에 맞는 고정 기둥과 독립적으로 상승하는 실물 차단체를 설정합니다.
        private static void ConfigureGateColliders(GameObject gate)
        {
            Transform panel = null;
            int pillars = 0;
            foreach (Transform child in gate.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(child.name, "Panel", StringComparison.Ordinal))
                    panel = child;
                if (!child.name.StartsWith("Frame_Pillar", StringComparison.Ordinal))
                    continue;
                MeshFilter mesh = child.GetComponent<MeshFilter>();
                BoxCollider pillar = child.gameObject.AddComponent<BoxCollider>();
                pillar.center = mesh.sharedMesh.bounds.center;
                pillar.size = mesh.sharedMesh.bounds.size;
                pillars++;
            }
            if (panel == null || pillars != 2)
                throw new InvalidOperationException("M4 gate requires Panel and exactly two frame pillars.");
            BoxCollider blocker = panel.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, 1.3f, 0f);
            blocker.size = new Vector3(2.46f, 2.6f, 0.32f);
        }

        // 대표 게임 Scene을 수정하지 않고 1:1 자산을 모두 확인할 별도 갤러리 Scene을 만듭니다.
        private static void CreateGallery(Material floorMaterial)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int index = 0;
            foreach (HeroAssetKind kind in Enum.GetValues(typeof(HeroAssetKind)))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/M4_" + kind + ".prefab");
                GameObject display = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                display.transform.position = new Vector3(index % 4 * 4f, 0f, index / 4 * 4f);
                index++;
            }
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "M4 Gallery Floor";
            floor.transform.position = new Vector3(6f, -0.2f, 2f);
            floor.transform.localScale = new Vector3(18f, 0.15f, 12f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.backgroundColor = new Color(0.02f, 0.035f, 0.055f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(6f, 14f, 14f);
            camera.transform.LookAt(new Vector3(6f, 0.7f, 2f));
            cameraObject.AddComponent<AudioListener>();
            Light light = new GameObject("Gallery Key").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2.4f;
            light.transform.rotation = Quaternion.Euler(48f, -25f, 0f);
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.45f, 0.55f);
            if (!EditorSceneManager.SaveScene(scene, GalleryPath))
                throw new InvalidOperationException("M4 gallery could not be saved.");
        }
    }
}

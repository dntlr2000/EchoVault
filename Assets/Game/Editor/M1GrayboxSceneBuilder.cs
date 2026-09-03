using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M1GrayboxSceneBuilder
    {
        private const string GameRoot = "Assets/Game";
        private const string GeneratedRoot = GameRoot + "/Generated/M1";
        private const string MaterialRoot = GeneratedRoot + "/Materials";
        private const string PrefabRoot = GeneratedRoot + "/Prefabs";
        private const string SceneRoot = GameRoot + "/Scenes";
        private const string ScenePath = SceneRoot + "/M1_Graybox.unity";

        // 메뉴에서 M1 회색 상자 자산과 장면을 다시 생성합니다.
        [MenuItem("Tools/Echo Vault/M1 회색 상자 생성")]
        public static void GenerateFromMenu()
        {
            Generate();
        }

        // Batchmode 검증에서 M1 자산과 장면을 생성합니다.
        public static void GenerateFromBatch()
        {
            Generate();
        }

        // 재질·Prefab·환경·게임플레이 인스턴스를 만들고 장면을 저장합니다.
        public static void Generate()
        {
            EnsureFolderHierarchy();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Dictionary<string, Material> materials = CreateMaterials();
            Dictionary<string, GameObject> prefabs = CreatePrefabs(materials);

            MissionDirector missionDirector = CreateMissionSystems(out MissionEnvironmentController environmentController);
            CreateEnvironment(materials, out Light[] alarmLights);
            CreateGameplayInstances(scene, prefabs);
            CreateCameraAndLighting();
            environmentController.Configure(missionDirector, alarmLights);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.25f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.08f, 0.1f, 0.14f);
            RenderSettings.fogDensity = 0.012f;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("M1 graybox scene could not be saved.");

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[M1] Graybox prefabs and scene generated: " + ScenePath);
        }

        // 필요한 Assets 하위 폴더를 순서대로 생성합니다.
        private static void EnsureFolderHierarchy()
        {
            EnsureFolder("Assets", "Game");
            EnsureFolder(GameRoot, "Generated");
            EnsureFolder(GameRoot + "/Generated", "M1");
            EnsureFolder(GeneratedRoot, "Materials");
            EnsureFolder(GeneratedRoot, "Prefabs");
            EnsureFolder(GameRoot, "Scenes");
        }

        // 부모 폴더 아래에 지정 폴더가 없을 때만 생성합니다.
        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }

        // 회색 상자 장면과 Prefab에서 공유할 URP 재질을 생성하거나 갱신합니다.
        private static Dictionary<string, Material> CreateMaterials()
        {
            Dictionary<string, Material> materials = new Dictionary<string, Material>();
            materials["Floor"] = CreateOrUpdateMaterial("M1_Floor", new Color(0.16f, 0.19f, 0.23f), Color.black);
            materials["Wall"] = CreateOrUpdateMaterial("M1_Wall", new Color(0.07f, 0.09f, 0.12f), Color.black);
            materials["Cover"] = CreateOrUpdateMaterial("M1_Cover", new Color(0.22f, 0.25f, 0.3f), Color.black);
            materials["Player"] = CreateOrUpdateMaterial("M1_Player", new Color(0.08f, 0.55f, 1f), new Color(0.02f, 0.2f, 0.6f));
            materials["Enemy"] = CreateOrUpdateMaterial("M1_Enemy", new Color(0.8f, 0.08f, 0.08f), new Color(0.6f, 0.01f, 0.01f));
            materials["Relay"] = CreateOrUpdateMaterial("M1_Relay", new Color(1f, 0.5f, 0.05f), new Color(0.7f, 0.18f, 0f));
            materials["Core"] = CreateOrUpdateMaterial("M1_Core", new Color(0.65f, 0.12f, 1f), new Color(0.7f, 0.05f, 1.2f));
            materials["Door"] = CreateOrUpdateMaterial("M1_Door", new Color(0.18f, 0.28f, 0.38f), new Color(0.02f, 0.08f, 0.14f));
            materials["Laser"] = CreateOrUpdateMaterial("M1_Laser", new Color(1f, 0.04f, 0.03f), new Color(1.4f, 0.01f, 0f));
            materials["PowerCell"] = CreateOrUpdateMaterial("M1_PowerCell", new Color(1f, 0.45f, 0.02f), new Color(1f, 0.12f, 0f));
            materials["Extraction"] = CreateOrUpdateMaterial("M1_Extraction", new Color(0.05f, 0.8f, 0.35f), new Color(0.02f, 0.8f, 0.2f));
            materials["Line"] = CreateOrUpdateMaterial("M1_Line", Color.red, Color.red);
            return materials;
        }

        // 이름이 같은 재질을 재사용하면서 기본색과 발광색을 갱신합니다.
        private static Material CreateOrUpdateMaterial(string name, Color baseColor, Color emissionColor)
        {
            string path = MaterialRoot + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                throw new System.InvalidOperationException("No compatible Lit shader was found.");

            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.color = baseColor;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emissionColor);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        // M1 게임플레이 대상별 Prefab을 생성하고 이름으로 반환합니다.
        private static Dictionary<string, GameObject> CreatePrefabs(Dictionary<string, Material> materials)
        {
            Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
            prefabs["Player"] = SavePrefab(CreatePlayerPrefab(materials), "M1_PlayerDrone");
            prefabs["Relay"] = SavePrefab(CreateRelayPrefab(materials), "M1_Relay");
            prefabs["Turret"] = SavePrefab(CreateTurretPrefab(materials), "M1_SecurityTurret");
            prefabs["Orb"] = SavePrefab(CreateOrbPrefab(materials), "M1_PatrolOrb");
            prefabs["Door"] = SavePrefab(CreateDoorPrefab(materials), "M1_VaultDoor");
            prefabs["Core"] = SavePrefab(CreateCorePrefab(materials), "M1_VaultCore");
            prefabs["Laser"] = SavePrefab(CreateLaserPrefab(materials), "M1_LaserGrid");
            prefabs["PowerCell"] = SavePrefab(CreatePowerCellPrefab(materials), "M1_PowerCell");
            prefabs["Extraction"] = SavePrefab(CreateExtractionPrefab(materials), "M1_ExtractionZone");
            return prefabs;
        }

        // 드론 조작, 자원과 회색 상자 본체가 포함된 플레이어 Prefab 원본을 만듭니다.
        private static GameObject CreatePlayerPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_PlayerDrone");
            root.tag = "Player";
            CharacterController characterController = root.AddComponent<CharacterController>();
            characterController.radius = 0.55f;
            characterController.height = 1.2f;
            characterController.center = new Vector3(0f, 0.6f, 0f);
            DamageReceiver health = root.AddComponent<DamageReceiver>();
            health.Configure(100f, true, false);
            root.AddComponent<PlayerDroneController>();
            root.AddComponent<DroneDash>();
            root.AddComponent<DronePulseWeapon>();
            root.AddComponent<DroneScanner>();
            root.AddComponent<PlayerInteractor>();

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            CreateVisualPrimitive(PrimitiveType.Sphere, visual.transform, "Body", Vector3.zero, new Vector3(1.15f, 0.48f, 1.25f), materials["Player"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, visual.transform, "Rotor_Left", new Vector3(-0.72f, 0f, 0f), new Vector3(0.38f, 0.08f, 0.38f), materials["Player"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, visual.transform, "Rotor_Right", new Vector3(0.72f, 0f, 0f), new Vector3(0.38f, 0.08f, 0.38f), materials["Player"], false);
            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(visual.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0f, 0.95f);
            return root;
        }

        // 전력 복구 상호작용과 스캔 표시가 포함된 중계기 Prefab 원본을 만듭니다.
        private static GameObject CreateRelayPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_Relay");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(1.6f, 2f, 1.6f);
            root.AddComponent<RelayGimmick>();
            root.AddComponent<ScanTarget>();
            CreateVisualPrimitive(PrimitiveType.Cylinder, root.transform, "Indicator", new Vector3(0f, 1.45f, 0f), new Vector3(0.45f, 0.45f, 0.45f), materials["Relay"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, root.transform, "Base", new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.55f, 0.7f), materials["Door"], false);
            return root;
        }

        // 회전 머리, 조준선, 체력과 경직을 갖는 포탑 Prefab 원본을 만듭니다.
        private static GameObject CreateTurretPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_SecurityTurret");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.9f, 0f);
            collider.size = new Vector3(1.25f, 1.8f, 1.25f);
            DamageReceiver health = root.AddComponent<DamageReceiver>();
            health.Configure(72f, false, true);
            root.AddComponent<SecurityTurret>();
            root.AddComponent<ScanTarget>();
            CreateVisualPrimitive(PrimitiveType.Cylinder, root.transform, "Base", new Vector3(0f, 0.45f, 0f), new Vector3(0.65f, 0.45f, 0.65f), materials["Wall"], false);

            GameObject head = new GameObject("Head");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            CreateVisualPrimitive(PrimitiveType.Cube, head.transform, "Housing", Vector3.zero, new Vector3(0.9f, 0.55f, 1.15f), materials["Enemy"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, head.transform, "Barrel", new Vector3(0f, 0f, 0.85f), new Vector3(0.16f, 0.65f, 0.16f), materials["Enemy"], false, new Vector3(90f, 0f, 0f));
            LineRenderer line = head.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 0.045f;
            line.startColor = Color.red;
            line.endColor = new Color(1f, 0.05f, 0.02f, 0.15f);
            line.sharedMaterial = materials["Line"];
            line.enabled = false;
            return root;
        }

        // Transform 이동 기반 순찰과 근접 공격을 갖는 감시구 Prefab 원본을 만듭니다.
        private static GameObject CreateOrbPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_PatrolOrb");
            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = 0.62f;
            DamageReceiver health = root.AddComponent<DamageReceiver>();
            health.Configure(48f, false, true);
            root.AddComponent<PatrolOrb>();
            root.AddComponent<ScanTarget>();
            CreateVisualPrimitive(PrimitiveType.Sphere, root.transform, "Body", Vector3.zero, Vector3.one * 1.15f, materials["Enemy"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, root.transform, "Ring", Vector3.zero, new Vector3(0.85f, 0.08f, 0.85f), materials["Door"], false);
            return root;
        }

        // 미션 상태에 따라 위로 열리는 금고 문 Prefab 원본을 만듭니다.
        private static GameObject CreateDoorPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_VaultDoor");
            root.AddComponent<VaultDoor>();
            root.AddComponent<ScanTarget>();
            GameObject panel = CreateVisualPrimitive(PrimitiveType.Cube, root.transform, "Panel", new Vector3(0f, 1.6f, 0f), new Vector3(5.2f, 3.2f, 0.6f), materials["Door"], true);
            panel.AddComponent<ScanTarget>();
            return root;
        }

        // 회전 시각과 회수 상호작용을 갖는 에코 코어 Prefab 원본을 만듭니다.
        private static GameObject CreateCorePrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_VaultCore");
            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = 0.9f;
            root.AddComponent<VaultCoreObjective>();
            root.AddComponent<ScanTarget>();
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            CreateVisualPrimitive(PrimitiveType.Sphere, visual.transform, "Core", Vector3.zero, Vector3.one * 1.3f, materials["Core"], false);
            CreateVisualPrimitive(PrimitiveType.Cylinder, visual.transform, "Halo", Vector3.zero, new Vector3(1.05f, 0.08f, 1.05f), materials["Core"], false);
            return root;
        }

        // 주기적 피해 Trigger와 발광 막대를 갖는 레이저 격자 Prefab 원본을 만듭니다.
        private static GameObject CreateLaserPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_LaserGrid");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(4.2f, 2f, 0.4f);
            root.AddComponent<LaserGrid>();
            root.AddComponent<ScanTarget>();
            CreateVisualPrimitive(PrimitiveType.Cube, root.transform, "Grid", new Vector3(0f, 1f, 0f), new Vector3(4.2f, 0.08f, 0.12f), materials["Laser"], false);
            CreateVisualPrimitive(PrimitiveType.Cube, root.transform, "GridHigh", new Vector3(0f, 1.8f, 0f), new Vector3(4.2f, 0.08f, 0.12f), materials["Laser"], false);
            return root;
        }

        // 파괴 시 범위 피해를 주는 불안정 전력 셀 Prefab 원본을 만듭니다.
        private static GameObject CreatePowerCellPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_PowerCell");
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.75f, 0f);
            collider.height = 1.5f;
            collider.radius = 0.42f;
            DamageReceiver health = root.AddComponent<DamageReceiver>();
            health.Configure(28f, false, true);
            root.AddComponent<ExplosivePowerCell>();
            root.AddComponent<ScanTarget>();
            CreateVisualPrimitive(PrimitiveType.Cylinder, root.transform, "Cell", new Vector3(0f, 0.75f, 0f), new Vector3(0.42f, 0.75f, 0.42f), materials["PowerCell"], false);
            return root;
        }

        // 경보 탈출 단계에서 최종 선택을 여는 추출 구역 Prefab 원본을 만듭니다.
        private static GameObject CreateExtractionPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("M1_ExtractionZone");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 0.5f, 0f);
            collider.size = new Vector3(4f, 1f, 4f);
            root.AddComponent<ExtractionZone>();
            CreateVisualPrimitive(PrimitiveType.Cube, root.transform, "Zone", new Vector3(0f, 0.03f, 0f), new Vector3(4f, 0.06f, 4f), materials["Extraction"], false);
            return root;
        }

        // 임시 원본을 지정 경로에 Prefab으로 저장하고 에셋 참조를 반환합니다.
        private static GameObject SavePrefab(GameObject root, string fileName)
        {
            string path = PrefabRoot + "/" + fileName + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (prefab == null)
                throw new System.InvalidOperationException("Failed to create prefab: " + path);
            return prefab;
        }

        // Primitive 시각 자식을 만들고 Transform·재질·Collider 포함 여부를 설정합니다.
        private static GameObject CreateVisualPrimitive(
            PrimitiveType type,
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider,
            Vector3? localEulerAngles = null)
        {
            GameObject child = GameObject.CreatePrimitive(type);

            child.name = name;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            child.transform.localEulerAngles = localEulerAngles ?? Vector3.zero;
            child.transform.localScale = localScale;
            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            Collider collider = child.GetComponent<Collider>();
            if (!keepCollider && collider != null)
                Object.DestroyImmediate(collider);
            return child;
        }

        // 미션 상태, 게임 흐름, HUD와 환경 상태 컨트롤러를 장면에 만듭니다.
        private static MissionDirector CreateMissionSystems(out MissionEnvironmentController environmentController)
        {
            GameObject systems = new GameObject("M1_MissionSystems");
            MissionDirector mission = systems.AddComponent<MissionDirector>();
            mission.ConfigureRequiredRelays(2);
            systems.AddComponent<GameFlowController>();
            systems.AddComponent<MissionHUD>();
            systems.AddComponent<M1PlayerSmokeRunner>();
            environmentController = systems.AddComponent<MissionEnvironmentController>();
            return mission;
        }

        // 바닥, 외벽, 금고 벽, 엄폐물과 비상등을 회색 상자 장면에 배치합니다.
        private static void CreateEnvironment(Dictionary<string, Material> materials, out Light[] alarmLights)
        {
            GameObject environment = new GameObject("M1_GrayboxEnvironment");
            CreateSceneCube(environment.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(48f, 0.5f, 36f), materials["Floor"], true);
            CreateSceneCube(environment.transform, "Wall_North_Left", new Vector3(-13.5f, 1.5f, 17.8f), new Vector3(21f, 3f, 0.5f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "Wall_North_Right", new Vector3(13.5f, 1.5f, 17.8f), new Vector3(21f, 3f, 0.5f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "Wall_South_Left", new Vector3(-14f, 1.5f, -17.8f), new Vector3(20f, 3f, 0.5f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "Wall_South_Right", new Vector3(14f, 1.5f, -17.8f), new Vector3(20f, 3f, 0.5f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "Wall_West", new Vector3(-23.8f, 1.5f, 0f), new Vector3(0.5f, 3f, 36f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "Wall_East", new Vector3(23.8f, 1.5f, 0f), new Vector3(0.5f, 3f, 36f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "VaultBarrier_Left", new Vector3(-13.5f, 1.5f, 8.5f), new Vector3(21f, 3f, 0.5f), materials["Wall"], true);
            CreateSceneCube(environment.transform, "VaultBarrier_Right", new Vector3(13.5f, 1.5f, 8.5f), new Vector3(21f, 3f, 0.5f), materials["Wall"], true);

            Vector3[] coverPositions =
            {
                new Vector3(-7f, 0.75f, -6f), new Vector3(7f, 0.75f, -4f),
                new Vector3(-10f, 0.75f, 3f), new Vector3(10f, 0.75f, 4f),
                new Vector3(-3.5f, 0.75f, 4f), new Vector3(4f, 0.75f, 1f)
            };
            for (int i = 0; i < coverPositions.Length; i++)
                CreateSceneCube(environment.transform, "Cover_" + (i + 1), coverPositions[i], new Vector3(2.2f, 1.5f, 2.2f), materials["Cover"], true);

            alarmLights = new[]
            {
                CreatePointLight("Alarm_Left", new Vector3(-14f, 4f, 3f), Color.red, false),
                CreatePointLight("Alarm_Right", new Vector3(14f, 4f, 3f), Color.red, false),
                CreatePointLight("Alarm_Vault", new Vector3(0f, 5f, 13f), Color.red, false)
            };
            CreatePointLight("RelayLight_Left", new Vector3(-14f, 4.5f, 3f), new Color(0.2f, 0.55f, 1f), true);
            CreatePointLight("RelayLight_Right", new Vector3(14f, 4.5f, 3f), new Color(0.2f, 0.55f, 1f), true);
            CreatePointLight("VaultLight", new Vector3(0f, 5f, 13f), new Color(0.55f, 0.25f, 1f), true);
        }

        // 장면용 Cube를 만들고 재질과 Collider 유지 여부를 설정합니다.
        private static GameObject CreateSceneCube(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = cube.GetComponent<Collider>();
            if (!keepCollider && collider != null)
                Object.DestroyImmediate(collider);
            return cube;
        }

        // Prefab 인스턴스를 대표 임무의 시작, 양 갈래 목표, 금고와 위험 위치에 배치합니다.
        private static void CreateGameplayInstances(Scene scene, Dictionary<string, GameObject> prefabs)
        {
            SpawnPrefab(scene, prefabs["Player"], "PlayerDrone", new Vector3(0f, 0.05f, -14f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Extraction"], "ExtractionZone", new Vector3(0f, 0f, -14f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Relay"], "Relay_A", new Vector3(-15f, 0f, 3f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Relay"], "Relay_B", new Vector3(15f, 0f, 3f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Door"], "VaultDoor", new Vector3(0f, 0f, 8.5f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Core"], "EchoCore", new Vector3(0f, 1.2f, 13f), Quaternion.identity);

            SpawnPrefab(scene, prefabs["Turret"], "Turret_Left", new Vector3(-11f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));
            SpawnPrefab(scene, prefabs["Turret"], "Turret_Right", new Vector3(11f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));
            SpawnPrefab(scene, prefabs["Turret"], "Turret_Vault", new Vector3(0f, 0f, 15.5f), Quaternion.Euler(0f, 180f, 0f));

            GameObject orbLeft = SpawnPrefab(scene, prefabs["Orb"], "PatrolOrb_Left", new Vector3(-8f, 1f, -2f), Quaternion.identity);
            orbLeft.GetComponent<PatrolOrb>()?.ConfigurePatrol(Vector3.forward, 3f);
            GameObject orbRight = SpawnPrefab(scene, prefabs["Orb"], "PatrolOrb_Right", new Vector3(8f, 1f, -1f), Quaternion.identity);
            orbRight.GetComponent<PatrolOrb>()?.ConfigurePatrol(Vector3.right, 3.5f);

            SpawnPrefab(scene, prefabs["Laser"], "LaserGrid_Left", new Vector3(-14f, 0f, -1f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["Laser"], "LaserGrid_Right", new Vector3(14f, 0f, -1f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["PowerCell"], "PowerCell_Left", new Vector3(-10f, 0f, 5f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["PowerCell"], "PowerCell_Right", new Vector3(10f, 0f, 5f), Quaternion.identity);
            SpawnPrefab(scene, prefabs["PowerCell"], "PowerCell_Center", new Vector3(3f, 0f, 3f), Quaternion.identity);
        }

        // Prefab을 지정 장면에 인스턴스화하고 이름과 Transform을 설정합니다.
        private static GameObject SpawnPrefab(
            Scene scene,
            GameObject prefab,
            string instanceName,
            Vector3 position,
            Quaternion rotation)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
                throw new System.InvalidOperationException("Failed to instantiate prefab: " + prefab.name);
            instance.name = instanceName;
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        // 메인 카메라, AudioListener와 방향광을 장면에 구성합니다.
        private static void CreateCameraAndLighting()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.035f, 0.055f);
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<TopDownCameraController>();
            cameraObject.transform.position = new Vector3(0f, 18f, -28f);
            cameraObject.transform.rotation = Quaternion.Euler(52f, 0f, 0f);

            GameObject directionalObject = new GameObject("Directional Light");
            Light directional = directionalObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.color = new Color(0.62f, 0.72f, 0.9f);
            directional.intensity = 1.2f;
            directional.shadows = LightShadows.Soft;
            directionalObject.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }

        // 지정 위치에 Point Light를 만들고 초기 활성 상태를 적용합니다.
        private static Light CreatePointLight(string name, Vector3 position, Color color, bool enabled)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.position = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 11f;
            light.intensity = 3.2f;
            light.color = color;
            light.shadows = LightShadows.Soft;
            lightObject.SetActive(enabled);
            return light;
        }

        // M1 장면을 첫 번째 활성 빌드 장면으로 등록하고 기존 장면을 보존합니다.
        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null || existing[i].path == ScenePath)
                    continue;
                scenes.Add(existing[i]);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

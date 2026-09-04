using System;
using System.Collections.Generic;
using CodexRemix1.Game;
using RogueDungeonLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M2EchoVaultSceneBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/M2_EchoVault.unity";
        private const string StagePath = "Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset";
        private const string PlayerPrefabPath = "Assets/Game/Generated/M1/Prefabs/M1_PlayerDrone.prefab";

        // 메뉴에서 LevelMaker Baked Stage 기반 대표 임무 Scene을 생성합니다.
        [MenuItem("Tools/Echo Vault/M2 Baked Stage Scene 생성")]
        public static void BuildFromMenu()
        {
            Build();
        }

        // Batchmode 검증에서 LevelMaker Baked Stage 기반 대표 임무 Scene을 생성합니다.
        public static void BuildFromBatch()
        {
            Build();
        }

        // StageDefinition, M1 시스템, Binder, Player와 카메라를 연결한 M2 Scene을 저장합니다.
        public static void Build()
        {
            DungeonStageDefinition stage =
                AssetDatabase.LoadAssetAtPath<DungeonStageDefinition>(StagePath);
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (stage == null || playerPrefab == null)
                throw new InvalidOperationException("M2 StageDefinition or M1 Player Prefab is missing.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlayerDroneController player = CreatePlayer(scene, playerPrefab);
            MissionDirector mission = CreateMissionSystems(out MissionEnvironmentController environment);
            DungeonStageBootstrap bootstrap = CreateDungeonRuntime(stage, player);
            M3NoraSceneFactory.Create(mission, player, bootstrap);
            Light keyLight = CreateCameraAndKeyLight();
            Light[] alarmLights = CreateAlarmLights(stage);
            environment.Configure(mission, alarmLights);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.25f, 0.34f);
            keyLight.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("M2 Scene could not be saved.");
            EnsureFirstBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[M2-SCENE] PASS path=" + ScenePath + " stageId=" + stage.stageId);
        }

        // M1 Player Prefab을 현재 Scene에 인스턴스화합니다.
        private static PlayerDroneController CreatePlayer(Scene scene, GameObject playerPrefab)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
            if (instance == null)
                throw new InvalidOperationException("Player Prefab could not be instantiated.");
            instance.name = "PlayerDrone";
            instance.transform.position = Vector3.zero;
            PlayerDroneController player = instance.GetComponent<PlayerDroneController>();
            if (player == null)
                throw new InvalidOperationException("Player Prefab is missing PlayerDroneController.");
            return player;
        }

        // M1 임무 상태, 게임 흐름, HUD, 경보 환경과 Player smoke를 생성합니다.
        private static MissionDirector CreateMissionSystems(
            out MissionEnvironmentController environmentController)
        {
            GameObject systems = new GameObject("M2_MissionSystems");
            MissionDirector mission = systems.AddComponent<MissionDirector>();
            mission.ConfigureRequiredRelays(2);
            systems.AddComponent<GameFlowController>();
            systems.AddComponent<MissionHUD>();
            systems.AddComponent<M2PlayerSmokeRunner>();
            environmentController = systems.AddComponent<MissionEnvironmentController>();
            return mission;
        }

        // RogueDungeonGenerator, Content Binder와 Bootstrap을 같은 런타임 루트에 연결합니다.
        private static DungeonStageBootstrap CreateDungeonRuntime(
            DungeonStageDefinition stage,
            PlayerDroneController player)
        {
            GameObject runtime = new GameObject("M2_EchoVaultRuntime");
            RogueDungeonGenerator generator = runtime.AddComponent<RogueDungeonGenerator>();
            DungeonContentBinder binder = runtime.AddComponent<DungeonContentBinder>();
            DungeonStageBootstrap bootstrap = runtime.AddComponent<DungeonStageBootstrap>();
            bootstrap.Configure(generator, stage, binder, player);
            return bootstrap;
        }

        // 플레이어 추적 카메라와 냉색 방향광을 생성합니다.
        private static Light CreateCameraAndKeyLight()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 180f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.035f, 0.055f);
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<TopDownCameraController>();

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.62f, 0.72f, 0.9f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            return light;
        }

        // 최종 Blueprint의 Stable spawn 위치를 사용해 재베이크 뒤에도 경보등을 목표 위에 배치합니다.
        private static Light[] CreateAlarmLights(DungeonStageDefinition stage)
        {
            DungeonStageOverrideApplyResult applied =
                DungeonStageOverrideApplier.Apply(stage.savedBlueprint, stage.stageOverrides);
            if (!applied.IsValid)
                throw new InvalidOperationException("M2 alarm anchors require a valid final Blueprint.");
            return new[]
            {
                CreatePointLight("Alarm_Entrance", FindAlarmAnchor(applied.FinalBlueprint, EchoVaultStageContract.ExtractionStableId)),
                CreatePointLight("Alarm_Hub", FindAlarmAnchor(applied.FinalBlueprint, "override:v1:echo-vault-patrol-orb-hub")),
                CreatePointLight("Alarm_Vault", FindAlarmAnchor(applied.FinalBlueprint, EchoVaultStageContract.VaultCoreStableId)),
                CreatePointLight("Alarm_RelayB", FindAlarmAnchor(applied.FinalBlueprint, EchoVaultStageContract.RelayBStableId))
            };
        }

        // 기존 Stable ID를 보존하면서 해당 spawn의 5m 위를 경보등 기준점으로 계산합니다.
        private static Vector3 FindAlarmAnchor(DungeonBlueprint blueprint, string stableId)
        {
            for (int i = 0; i < blueprint.spawns.Count; i++)
            {
                DungeonSpawnRecord spawn = blueprint.spawns[i];
                if (spawn != null && string.Equals(spawn.spawnId, stableId, StringComparison.Ordinal))
                    return spawn.localPosition + Vector3.up * 5f;
            }
            throw new InvalidOperationException("M2 alarm anchor Stable ID is missing: " + stableId);
        }

        // 지정 위치에 비활성 붉은 경보 Point Light를 만듭니다.
        private static Light CreatePointLight(string name, Vector3 position)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.position = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Color.red;
            light.range = 16f;
            light.intensity = 4f;
            light.shadows = LightShadows.None;
            lightObject.SetActive(false);
            return light;
        }

        // M2 Scene을 첫 Build Scene으로 두고 기존 M1·Sample Scene 항목을 보존합니다.
        private static void EnsureFirstBuildScene(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (!string.Equals(existing[i].path, scenePath, StringComparison.Ordinal))
                    scenes.Add(existing[i]);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

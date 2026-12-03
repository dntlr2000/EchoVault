using System;
using System.Linq;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game
{
    [Serializable]
    public sealed class GameVerificationSnapshot
    {
        public string contractVersion;
        public string scene;
        public string stageId;
        public int seed;
        public string sourceHash;
        public string overrideHash;
        public string finalHash;
        public string[] stableIds;
        public int boundContents;
        public Vector3 playerPosition;
        public float health;
        public MissionPhase phase;
        public MissionFinalChoice choice;
        public int relays;
        public bool failed;
        public string failureReason;
        public bool escapePrepared;
        public bool escapeActive;
        public float escapeTotalSeconds;
        public float escapeRemainingSeconds;
        public string escapeUrgency;
        public bool escapeRouteValid;
        public float escapeRouteDistanceMeters;
        public int escapeRenderedSegments;
        public bool paused;
        public string environment;
        public int effectCapacity;
        public int activeEffects;
        public int soundCapacity;
        public int activeSounds;
        public bool endingPlaying;
        public float endingSeconds;
        public int width;
        public int height;
        public float uiScale;
    }

    [DisallowMultipleComponent]
    public sealed class GameVerificationFacade : MonoBehaviour
    {
        public const string ContractVersion = "echo-vault-player-v1.0";
        public GameFlowController Flow => GetComponent<GameFlowController>();
        public GameSessionController Session => GetComponent<GameSessionController>();
        public PlayerDroneController Player => FindAnyObjectByType<PlayerDroneController>();
        public DungeonStageBootstrap Stage => FindAnyObjectByType<DungeonStageBootstrap>();
        public MissionVfxController Effects => GetComponent<MissionVfxController>();
        public MissionAudioController Audio => GetComponent<MissionAudioController>();
        public MissionEndingDirector Ending => GetComponent<MissionEndingDirector>();

        // 실제 필수 서비스·자산·대표 Stage 계약이 준비됐을 때만 공개 스냅샷을 반환합니다.
        public GameVerificationSnapshot Capture(bool requireRepresentativeStage = true)
        {
            MissionDirector mission = MissionDirector.Instance;
            PlayerDroneController player = Player;
            Require(mission != null && Flow != null && Session != null && player != null, "Mission services are missing.");
            Require(FindObjectsByType<GameVerificationFacade>().Length == 1 &&
                FindObjectsByType<GameSessionController>().Length == 1 && FindObjectsByType<MissionFeedback>().Length == 1,
                "Scene service ownership is not unique.");
            Require(player.Weapon != null && player.Dash != null && player.Scanner != null && player.Interactor != null,
                "A player action component is missing.");
            Require(player.GetComponent<DamageReceiver>() != null && player.GetComponent<CharacterController>() != null,
                "Player health or physical controller is missing.");
            MissionPresentationProfile profile = MissionPresentationProfile.LoadRequired();
            Require(Effects != null && Effects.Capacity == profile.effectPoolSize && Audio != null && Audio.IsReady &&
                Audio.Capacity == profile.voicePoolSize && Ending != null && Ending.Duration >= 20f && Ending.Duration <= 30f,
                "Presentation services are incomplete.");
            Require(FindAnyObjectByType<MissionHUD>() != null && Camera.main != null &&
                FindObjectsByType<AudioListener>().Count(listener => listener.enabled) == 1, "HUD, camera or single audio listener is missing.");
            RequireNoMissingScripts();
            DungeonStageBootstrap bootstrap = Stage;
            if (requireRepresentativeStage) ValidateStage(bootstrap);
            DungeonStageInstance stage = bootstrap != null ? bootstrap.CurrentStage : null;
            var snapshot = new GameVerificationSnapshot
            {
                contractVersion = ContractVersion, scene = SceneManager.GetActiveScene().name,
                stageId = stage != null ? stage.Definition.stageId : string.Empty,
                seed = stage != null ? stage.ActiveSeed : 0,
                sourceHash = stage != null ? stage.SourceBlueprintHash : string.Empty,
                overrideHash = stage != null ? stage.OverrideHash : string.Empty,
                finalHash = stage != null ? stage.FinalBlueprintHash : string.Empty,
                stableIds = stage != null ? stage.Root.GetComponentsInChildren<DungeonSpawnIdentity>(true)
                    .Select(identity => identity.SpawnId).OrderBy(value => value, StringComparer.Ordinal).ToArray() : Array.Empty<string>(),
                boundContents = bootstrap != null && bootstrap.ContentBinder.LastReport != null ? bootstrap.ContentBinder.LastReport.BoundObjectCount : 0,
                playerPosition = player.transform.position, health = player.GetComponent<DamageReceiver>().CurrentHealth,
                phase = mission.Phase, choice = mission.FinalChoice, relays = mission.ActivatedRelayCount, failed = mission.HasFailed,
                paused = Session.IsPaused, environment = FindAnyObjectByType<MissionEnvironmentController>()?.EnvironmentState ?? string.Empty,
                effectCapacity = Effects.Capacity, activeEffects = Effects.ActiveCount,
                soundCapacity = Audio.Capacity, activeSounds = Audio.ActiveVoices,
                endingPlaying = Ending.IsPlaying, endingSeconds = Ending.Elapsed,
                width = Screen.width, height = Screen.height, uiScale = MissionUiLayout.Scale
            };
            MissionEscapeSnapshot escape = mission.Escape != null ? mission.Escape.Snapshot : default;
            snapshot.failureReason = mission.FailureReason.ToString();
            snapshot.escapePrepared = escape.Prepared; snapshot.escapeActive = escape.Active;
            snapshot.escapeTotalSeconds = escape.TotalSeconds; snapshot.escapeRemainingSeconds = escape.RemainingSeconds;
            snapshot.escapeUrgency = escape.Urgency.ToString(); snapshot.escapeRouteValid = escape.RouteValid;
            snapshot.escapeRouteDistanceMeters = escape.RouteDistanceMeters;
            EscapeRoutePresenter routePresenter = GetComponent<EscapeRoutePresenter>();
            snapshot.escapeRenderedSegments = routePresenter != null && routePresenter.IsVisible ? routePresenter.RenderedSegmentCount : 0;
            Require(snapshot.stableIds.Distinct(StringComparer.Ordinal).Count() == snapshot.stableIds.Length, "Duplicate live Stable ID.");
            return snapshot;
        }

        // 공개 시작 명령만 호출하며 임무 상태 필드를 직접 덮어쓰지 않습니다.
        public void BeginMission()
        {
            Require(Flow != null, "Game flow is missing.");
            Flow.StartMissionImmediately();
        }

        // 실제 거리·Collider를 검사하는 기존 상호작용 경로를 검증자가 재사용하게 합니다.
        public bool Interact()
        {
            Require(Player != null && Player.Interactor != null, "Player interaction is missing.");
            return Player.Interactor.TryInteract();
        }

        // 현재 최종 선택 단계의 기존 권한 API만 사용해 엔딩을 요청합니다.
        public bool ChooseEnding(MissionFinalChoice choice)
        {
            Require(MissionDirector.Instance != null, "Mission director is missing.");
            return !Session.IsPaused && MissionDirector.Instance.ResolveFinalChoice(choice);
        }

        // 정상 재시작 경로를 사용해 Scene 단위 상태와 연출 풀을 모두 폐기합니다.
        public void Restart()
        {
            Require(Flow != null, "Game flow is missing.");
            Flow.RestartMission();
        }

        // 고정 Stage의 ID·시드·세 해시·초기 바인딩을 모두 비교해 일부 증거만으로 통과하지 않습니다.
        private static void ValidateStage(DungeonStageBootstrap bootstrap)
        {
            Require(bootstrap != null && bootstrap.IsReady && bootstrap.CurrentStage != null &&
                string.IsNullOrEmpty(bootstrap.FailureMessage), "Representative Stage is not ready.");
            DungeonStageInstance stage = bootstrap.CurrentStage;
            Require(stage.Definition != null && stage.Definition.stageId == EchoVaultStageContract.StageId &&
                stage.ActiveSeed == EchoVaultStageContract.Seed && stage.SourceBlueprintHash == EchoVaultStageContract.SourceBlueprintHash &&
                stage.OverrideHash == EchoVaultStageContract.OverrideHash && stage.FinalBlueprintHash == EchoVaultStageContract.FinalBlueprintHash,
                "Representative Stage identity drifted.");
            Require(bootstrap.ContentBinder != null && bootstrap.ContentBinder.LastReport != null &&
                bootstrap.ContentBinder.LastReport.IsValid && bootstrap.ContentBinder.LastReport.BoundObjectCount == 16,
                "Representative content binding is incomplete.");
        }

        // 활성·비활성 오브젝트 모두에서 직렬화된 Missing Script를 실패로 보고합니다.
        private static void RequireNoMissingScripts()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    Require(child.GetComponents<MonoBehaviour>().All(component => component != null), "Missing Script at " + child.name);
        }

        // 필수 증거 부족은 예외로 전달해 외부 검증기가 성공으로 승격하지 못하게 합니다.
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[M6-CONTRACT] " + message);
        }
    }
}

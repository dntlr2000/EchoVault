using System;
using System.Collections;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DungeonStageBootstrap : MonoBehaviour
    {
        [SerializeField] private RogueDungeonGenerator generator;
        [SerializeField] private DungeonStageDefinition stageDefinition;
        [SerializeField] private DungeonContentBinder contentBinder;
        [SerializeField] private PlayerDroneController player;
        [SerializeField] private Vector3 playerSpawnOffset = new Vector3(0f, 0.2f, 0f);

        private DungeonStageInstance currentStage;
        private bool subscribed;

        public bool IsReady { get; private set; }
        public string FailureMessage { get; private set; }
        public DungeonStageInstance CurrentStage { get { return currentStage; } }
        public DungeonContentBinder ContentBinder { get { return contentBinder; } }
        public RogueDungeonGenerator Generator { get { return generator; } }

        public event Action<DungeonStageInstance> StageReady;
        public event Action<string> StageFailed;

        // Generator, StageDefinition, Binder와 Player 참조를 Scene Builder에서 연결합니다.
        public void Configure(
            RogueDungeonGenerator stageGenerator,
            DungeonStageDefinition definition,
            DungeonContentBinder binder,
            PlayerDroneController playerController)
        {
            generator = stageGenerator;
            stageDefinition = definition;
            contentBinder = binder;
            player = playerController;
            if (generator != null)
                generator.stageDefinition = stageDefinition;
            if (contentBinder != null)
                contentBinder.Configure(generator);
        }

        // 직렬화 참조를 보강하고 Generator에 대표 StageDefinition을 할당합니다.
        private void Awake()
        {
            ResolveReferences();
            if (generator != null && stageDefinition != null)
                generator.stageDefinition = stageDefinition;
        }

        // Generator 완료 이벤트를 구독해 동기 Baked 로드도 놓치지 않게 합니다.
        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
        }

        // Generator Start 이후에도 Stage가 없으면 대표 Definition 로드를 명시적으로 요청합니다.
        private IEnumerator Start()
        {
            yield return null;
            if (generator == null || stageDefinition == null)
            {
                Fail("Generator or StageDefinition is missing.");
                yield break;
            }
            if (generator.CurrentStageInstance == null)
                generator.LoadStageDefinition();
            else
                CompleteBinding(generator.CurrentStageInstance);
        }

        // 장면 해제 전에 Generator 완료 이벤트 구독을 정리합니다.
        private void OnDisable()
        {
            Unsubscribe();
        }

        // 테스트와 재시작 흐름이 동일한 Saved Baked Stage를 다시 로드하게 합니다.
        public void ReloadStage()
        {
            IsReady = false;
            FailureMessage = string.Empty;
            currentStage = null;
            ResolveReferences();
            if (generator == null || stageDefinition == null)
            {
                Fail("Generator or StageDefinition is missing.");
                return;
            }
            generator.stageDefinition = stageDefinition;
            generator.LoadStageDefinition();
        }

        // Generation 완료 시 Generator의 최신 StageInstance를 제품 바인딩으로 전달합니다.
        private void HandleGenerationCompleted(GenerationReport report)
        {
            if (generator != null && generator.CurrentStageInstance != null)
                CompleteBinding(generator.CurrentStageInstance);
        }

        // Stage 계약과 콘텐츠 바인딩을 검증한 뒤 플레이어를 입구에 배치합니다.
        private void CompleteBinding(DungeonStageInstance stageInstance)
        {
            if (IsReady && ReferenceEquals(currentStage, stageInstance))
                return;
            try
            {
                ValidateStageContract(stageInstance);
                DungeonContentBindingReport binding = contentBinder.Bind(stageInstance);
                if (!binding.IsValid)
                    throw new InvalidOperationException(binding.ToString());
                currentStage = stageInstance;
                PlacePlayerAtEntrance();
                IsReady = true;
                FailureMessage = string.Empty;
                StageReady?.Invoke(currentStage);
                Debug.Log(
                    "[M2-BOOT] READY stageId=" + stageDefinition.stageId +
                    " seed=" + currentStage.ActiveSeed +
                    " final=" + currentStage.FinalBlueprintHash +
                    " bound=" + binding.BoundObjectCount,
                    this);
            }
            catch (Exception exception)
            {
                Fail(exception.Message);
            }
        }

        // Stage ID, 모드, seed와 source/override/final hash가 handoff 계약과 같은지 확인합니다.
        private void ValidateStageContract(DungeonStageInstance stageInstance)
        {
            if (stageInstance == null || stageInstance.Definition == null || stageInstance.Root == null)
                throw new InvalidOperationException("Loaded StageInstance is incomplete.");
            if (!string.Equals(stageInstance.Definition.stageId, EchoVaultStageContract.StageId, StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected stageId: " + stageInstance.Definition.stageId);
            if (stageInstance.SourceMode != DungeonStageSourceMode.SavedBlueprint ||
                stageInstance.BuildMode != DungeonStageBuildMode.BakedPrefab)
                throw new InvalidOperationException("ECHO VAULT must load SavedBlueprint+BakedPrefab.");
            if (stageInstance.ActiveSeed != EchoVaultStageContract.Seed ||
                stageInstance.Definition.generatorVersion != EchoVaultStageContract.GeneratorVersion)
                throw new InvalidOperationException("Seed or generatorVersion mismatch.");
            if (!string.Equals(stageInstance.SourceBlueprintHash, EchoVaultStageContract.SourceBlueprintHash, StringComparison.Ordinal) ||
                !string.Equals(stageInstance.OverrideHash, EchoVaultStageContract.OverrideHash, StringComparison.Ordinal) ||
                !string.Equals(stageInstance.FinalBlueprintHash, EchoVaultStageContract.FinalBlueprintHash, StringComparison.Ordinal))
                throw new InvalidOperationException("Stage handoff hash mismatch.");
        }

        // Extraction Stable ID를 대표 입구로 사용해 플레이어와 추적 카메라를 배치합니다.
        private void PlacePlayerAtEntrance()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
            DungeonSpawnIdentity entrance =
                contentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            if (player == null || entrance == null)
                throw new InvalidOperationException("Player or extraction Stable ID is missing.");
            HeroVisualController playerVisual = HeroAssetLibrary.Attach(player.gameObject, HeroAssetKind.PlayerDrone);
            player.Weapon.ConfigureMuzzle(playerVisual.RequirePart("Muzzle"));
            player.TeleportTo(entrance.transform.position + playerSpawnOffset);
            TopDownCameraController cameraController = FindAnyObjectByType<TopDownCameraController>();
            cameraController?.SnapToTarget();
        }

        // 비어 있는 장면 참조를 같은 Scene의 M2 구성요소로 보강합니다.
        private void ResolveReferences()
        {
            if (generator == null)
                generator = GetComponent<RogueDungeonGenerator>();
            if (generator == null)
                generator = FindAnyObjectByType<RogueDungeonGenerator>();
            if (contentBinder == null)
                contentBinder = GetComponent<DungeonContentBinder>();
            if (contentBinder == null)
                contentBinder = FindAnyObjectByType<DungeonContentBinder>();
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
        }

        // 유효한 Generator 완료 이벤트를 한 번만 구독합니다.
        private void Subscribe()
        {
            if (subscribed || generator == null)
                return;
            generator.GenerationCompleted += HandleGenerationCompleted;
            subscribed = true;
        }

        // 현재 Generator 완료 이벤트에서 중복 없이 구독을 해제합니다.
        private void Unsubscribe()
        {
            if (!subscribed || generator == null)
                return;
            generator.GenerationCompleted -= HandleGenerationCompleted;
            subscribed = false;
        }

        // Stage 준비 실패를 fail-closed 상태와 오류 로그로 남깁니다.
        private void Fail(string message)
        {
            IsReady = false;
            FailureMessage = string.IsNullOrWhiteSpace(message) ? "Unknown M2 bootstrap failure." : message.Trim();
            Debug.LogError("[M2-BOOT] FAIL " + FailureMessage, this);
            StageFailed?.Invoke(FailureMessage);
        }
    }
}

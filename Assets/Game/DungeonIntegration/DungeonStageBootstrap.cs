using System;
using System.Collections;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DungeonStageBootstrap : MonoBehaviour
    {
        private const int MaximumRemixSeedAttempts = 6;

        [SerializeField] private RogueDungeonGenerator generator;
        [SerializeField] private DungeonStageDefinition stageDefinition;
        [SerializeField] private DungeonContentBinder contentBinder;
        [SerializeField] private PlayerDroneController player;
        [SerializeField] private Vector3 playerSpawnOffset = new Vector3(0f, 0.2f, 0f);
        [SerializeField] private EchoVaultEnvironmentArtProfile environmentArtProfile;
        [SerializeField] private EchoVaultStageDecorator stageDecorator;

        private DungeonStageInstance currentStage;
        private DungeonStageDefinition representativeStageDefinition;
        private DungeonStageDefinition runtimeRemixDefinition;
        private RogueDungeonSettings runtimeRemixRecipe;
        private EchoVaultRemixMissionPlanner runtimeRemixPlanner;
        private EchoVaultRemixTierPreset activeRemixPreset;
        private EchoVaultRunDescriptor activeRunDescriptor;
        private EchoVaultRunKind activeRunKind;
        private MissionDirector missionDirector;
        private bool subscribed;
        private bool missionCompletionSubscribed;
        private bool completionRecorded;

        public bool IsReady { get; private set; }
        public string FailureMessage { get; private set; }
        public DungeonStageInstance CurrentStage { get { return currentStage; } }
        public DungeonContentBinder ContentBinder { get { return contentBinder; } }
        public RogueDungeonGenerator Generator { get { return generator; } }
        public EchoVaultRunKind ActiveRunKind { get { return activeRunKind; } }
        public EchoVaultRunDescriptor ActiveRunDescriptor { get { return activeRunDescriptor; } }
        public int ActiveDifficultyTier { get { return activeRemixPreset != null ? activeRemixPreset.Tier : 0; } }
        public bool IsRemixRun { get { return activeRunKind == EchoVaultRunKind.Remix; } }
        public EchoVaultEnvironmentArtProfile EnvironmentArtProfile { get { return environmentArtProfile; } }
        public EchoVaultDecorationReport DecorationReport
        {
            get { return stageDecorator != null ? stageDecorator.LastReport : null; }
        }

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
            representativeStageDefinition = definition;
            activeRunKind = EchoVaultRunKind.Representative;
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
            representativeStageDefinition = stageDefinition;
            activeRunKind = EchoVaultRunCoordinator.ConsumeRequestedKind();
            if (activeRunKind == EchoVaultRunKind.Remix &&
                !Application.isEditor && !EchoVaultRunProgression.IsRemixUnlocked)
                activeRunKind = EchoVaultRunKind.Representative;
            if (activeRunKind == EchoVaultRunKind.Remix)
                PrepareRemixRuntimeDefinition(EchoVaultRunCoordinator.CurrentDescriptor);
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
            SubscribeMissionCompletion();
            if (generator == null || stageDefinition == null)
            {
                Fail("Generator or StageDefinition is missing.");
                yield break;
            }
            if (IsRemixRun)
                LoadRemixWithBoundedRetries();
            else if (generator.CurrentStageInstance == null)
                generator.LoadStageDefinition();
            else
                CompleteBinding(generator.CurrentStageInstance);
        }

        // 장면 해제 전에 Generator 완료 이벤트 구독을 정리합니다.
        private void OnDisable()
        {
            Unsubscribe();
            UnsubscribeMissionCompletion();
        }

        // Scene 수명이 끝날 때 Bootstrap이 만든 런타임 Definition·Recipe·Planner만 정리합니다.
        private void OnDestroy()
        {
            ReleaseRemixRuntimeAssets();
        }

        // 테스트와 재시작 흐름이 동일한 Saved Baked Stage를 다시 로드하게 합니다.
        public void ReloadStage()
        {
            FindAnyObjectByType<MissionEscapeController>()?.ClearStage();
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
            if (IsRemixRun && activeRunDescriptor != null)
                generator.LoadStageDefinitionWithRunSeed(
                    activeRunDescriptor.seed,
                    CreateRequestId(activeRunDescriptor),
                    runtimeRemixPlanner);
            else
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
                IReadOnlyDictionary<string, int> expectedCounts = IsRemixRun
                    ? activeRemixPreset.CreateExpectedContentCounts()
                    : EchoVaultStageContract.ExpectedContentCounts;
                DungeonContentBindingReport binding = contentBinder.Bind(
                    stageInstance,
                    expectedCounts,
                    IsRemixRun ? activeRemixPreset.ThreatHealthMultiplier : 1f);
                if (!binding.IsValid)
                    throw new InvalidOperationException(binding.ToString());
                currentStage = stageInstance;
                ApplyRuntimeStagePresentation();
                PlacePlayerAtEntrance();
                MissionEscapeController escape = FindAnyObjectByType<MissionEscapeController>();
                if (escape == null) throw new InvalidOperationException("M9 escape authority is missing.");
                escape.Prepare(stageInstance, player);
                IsReady = true;
                FailureMessage = string.Empty;
                if (IsRemixRun)
                    FinalizeRunDescriptor();
                else
                    EchoVaultRunCoordinator.SetCurrentDescriptor(null);
                StageReady?.Invoke(currentStage);
                Debug.Log(
                    "[M2-BOOT] READY mode=" + activeRunKind +
                    " stageId=" + stageDefinition.stageId +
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
            if (IsRemixRun)
            {
                ValidateRemixStageContract(stageInstance);
                return;
            }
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

        // Procedural RuntimeBuild, RunSeed, Tier별 수량·방 분리·우회 경로를 대표 hash와 독립적으로 검증합니다.
        private void ValidateRemixStageContract(DungeonStageInstance stageInstance)
        {
            if (!string.Equals(stageInstance.Definition.stageId, EchoVaultStageContract.RemixStageId, StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected Remix stageId: " + stageInstance.Definition.stageId);
            if (stageInstance.SourceMode != DungeonStageSourceMode.Procedural ||
                stageInstance.BuildMode != DungeonStageBuildMode.RuntimeBuild)
                throw new InvalidOperationException("Remix must load Procedural+RuntimeBuild.");
            if (stageInstance.Definition.seedPolicy != DungeonStageSeedPolicy.RunSeed ||
                stageInstance.Definition.generatorVersion != EchoVaultStageContract.GeneratorVersion)
                throw new InvalidOperationException("Remix must use StableV2 with RunSeed.");
            if (activeRunDescriptor == null || stageInstance.ActiveSeed != activeRunDescriptor.seed)
                throw new InvalidOperationException("Remix active seed does not match its Run Descriptor.");
            if (!EchoVaultRemixMissionPlanner.ValidateBlueprint(
                    stageInstance.Blueprint,
                    activeRemixPreset,
                    out string failure))
                throw new InvalidOperationException(failure);
        }

        // Extraction Stable ID를 대표 입구로 사용해 플레이어와 추적 카메라를 배치합니다.
        private void PlacePlayerAtEntrance()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
            DungeonSpawnIdentity entrance = IsRemixRun
                ? FirstByContentKey(EchoVaultStageContract.ExtractionKey)
                : contentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            if (player == null || entrance == null)
                throw new InvalidOperationException("Player or extraction Stable ID is missing.");
            HeroVisualController playerVisual = HeroAssetLibrary.Attach(player.gameObject, HeroAssetKind.PlayerDrone);
            player.Weapon.ConfigureMuzzle(playerVisual.RequirePart("Muzzle"));
            player.TeleportTo(entrance.transform.position + playerSpawnOffset);
            TopDownCameraController cameraController = FindAnyObjectByType<TopDownCameraController>();
            cameraController?.SnapToTarget();
        }

        // Remix용 불변 Tier, Recipe 복사본, Planner와 Procedural StageDefinition을 준비합니다.
        private void PrepareRemixRuntimeDefinition(EchoVaultRunDescriptor requestedDescriptor)
        {
            if (representativeStageDefinition == null || representativeStageDefinition.recipe == null)
            {
                activeRunKind = EchoVaultRunKind.Representative;
                return;
            }

            int runIndex = requestedDescriptor != null
                ? Mathf.Max(0, requestedDescriptor.runIndex)
                : EchoVaultRunProgression.RemixClearCount;
            int tier = requestedDescriptor != null
                ? requestedDescriptor.tier
                : EchoVaultRemixTierPreset.ForClearCount(runIndex).Tier;
            activeRemixPreset = EchoVaultRemixTierPreset.ForTier(tier);
            int seed = requestedDescriptor != null
                ? requestedDescriptor.seed
                : EchoVaultRunProgression.CreateCandidateSeed(runIndex, activeRemixPreset.Tier, 0);
            int attempt = requestedDescriptor != null ? Mathf.Max(0, requestedDescriptor.attempt) : 0;
            activeRunDescriptor = new EchoVaultRunDescriptor
            {
                runIndex = runIndex,
                tier = activeRemixPreset.Tier,
                seed = seed,
                attempt = attempt
            };
            runtimeRemixRecipe = activeRemixPreset.CreateRuntimeRecipe(
                representativeStageDefinition.recipe,
                seed);
            runtimeRemixPlanner = EchoVaultRemixMissionPlanner.Create(activeRemixPreset);
            runtimeRemixDefinition = ScriptableObject.CreateInstance<DungeonStageDefinition>();
            runtimeRemixDefinition.name = "EchoVault_Remix_RuntimeDefinition";
            runtimeRemixDefinition.hideFlags = HideFlags.HideAndDontSave;
            runtimeRemixDefinition.stageId = EchoVaultStageContract.RemixStageId;
            runtimeRemixDefinition.sourceMode = DungeonStageSourceMode.Procedural;
            runtimeRemixDefinition.buildMode = DungeonStageBuildMode.RuntimeBuild;
            runtimeRemixDefinition.recipe = runtimeRemixRecipe;
            runtimeRemixDefinition.seedPolicy = DungeonStageSeedPolicy.RunSeed;
            runtimeRemixDefinition.fixedSeed = seed;
            runtimeRemixDefinition.generatorVersion = EchoVaultStageContract.GeneratorVersion;
            runtimeRemixDefinition.contentCatalog = representativeStageDefinition.contentCatalog;
            runtimeRemixDefinition.missingContentPolicy = DungeonMissingContentPolicy.Error;
            runtimeRemixDefinition.blueprintPostprocessor = runtimeRemixPlanner;
            runtimeRemixDefinition.loadOnPlay = false;
            stageDefinition = runtimeRemixDefinition;
        }

        // 결정적 seed 후보를 제한 횟수만 시도하고 마지막 유효 seed 또는 대표 Stage로 fail-closed 복귀합니다.
        private void LoadRemixWithBoundedRetries()
        {
            EchoVaultRunDescriptor requested = EchoVaultRunCoordinator.CurrentDescriptor;
            HashSet<int> attemptedSeeds = new HashSet<int>();
            if (requested != null && TryLoadRemixCandidate(requested.seed, requested.attempt, attemptedSeeds))
                return;

            for (int attempt = 0; attempt < MaximumRemixSeedAttempts; attempt++)
            {
                int seed = EchoVaultRunProgression.CreateCandidateSeed(
                    activeRunDescriptor.runIndex,
                    activeRemixPreset.Tier,
                    attempt);
                if (TryLoadRemixCandidate(seed, attempt, attemptedSeeds))
                    return;
            }

            if (EchoVaultRunProgression.TryGetLastValidDescriptor(out EchoVaultRunDescriptor lastValid) &&
                lastValid.tier == activeRemixPreset.Tier &&
                TryLoadRemixCandidate(lastValid.seed, lastValid.attempt, attemptedSeeds))
                return;

            Debug.LogError("[M7-REMIX] All deterministic seed candidates failed; loading representative Stage.", this);
            FallbackToRepresentativeStage();
        }

        // 중복되지 않은 한 seed를 동기 로드하고 제품 바인딩 성공 여부를 반환합니다.
        private bool TryLoadRemixCandidate(int seed, int attempt, ISet<int> attemptedSeeds)
        {
            if (!attemptedSeeds.Add(seed))
                return false;
            IsReady = false;
            FailureMessage = string.Empty;
            currentStage = null;
            activeRunDescriptor.seed = seed;
            activeRunDescriptor.attempt = attempt;
            runtimeRemixDefinition.fixedSeed = seed;
            runtimeRemixRecipe.seed = seed;
            try
            {
                generator.stageDefinition = runtimeRemixDefinition;
                generator.LoadStageDefinitionWithRunSeed(
                    seed,
                    CreateRequestId(activeRunDescriptor),
                    runtimeRemixPlanner);
                return IsReady;
            }
            catch (Exception exception)
            {
                FailureMessage = exception.Message;
                Debug.LogWarning("[M7-REMIX] seed=" + seed + " rejected: " + exception.Message, this);
                return false;
            }
        }

        // Remix 구성요소를 해제하고 변경하지 않은 대표 Baked Definition을 다시 로드합니다.
        private void FallbackToRepresentativeStage()
        {
            activeRunKind = EchoVaultRunKind.Representative;
            activeRunDescriptor = null;
            activeRemixPreset = null;
            stageDefinition = representativeStageDefinition;
            EchoVaultRunCoordinator.SetCurrentDescriptor(null);
            generator.stageDefinition = representativeStageDefinition;
            IsReady = false;
            FailureMessage = string.Empty;
            currentStage = null;
            generator.LoadStageDefinition();
        }

        // 생성된 descriptor에 Core가 확정한 hash들을 기록하고 다음 재시작용으로 보존합니다.
        private void FinalizeRunDescriptor()
        {
            activeRunDescriptor.recipeHash = currentStage.Blueprint.recipeHash ?? string.Empty;
            activeRunDescriptor.catalogHash = currentStage.Blueprint.catalogPlanningHash ?? string.Empty;
            activeRunDescriptor.finalBlueprintHash = currentStage.FinalBlueprintHash ?? string.Empty;
            EchoVaultRunCoordinator.SetCurrentDescriptor(activeRunDescriptor);
            EchoVaultRunProgression.StoreLastValidDescriptor(activeRunDescriptor);
            Debug.Log("[M7-RUN] " + activeRunDescriptor.ToJson(), this);
        }

        // 런 descriptor를 Core 요청과 Planner 태그에 사용할 짧은 결정적 ID로 변환합니다.
        private static string CreateRequestId(EchoVaultRunDescriptor descriptor)
        {
            return "run-" + descriptor.runIndex + "-tier-" + descriptor.tier + "-attempt-" + descriptor.attempt;
        }

        // 런타임 Geometry 계약을 확인한 뒤 대표·Remix Stage 모두에 M8 표면과 결정적 장식을 적용합니다.
        private void ApplyRuntimeStagePresentation()
        {
            if (currentStage == null)
                return;
            if (IsRemixRun)
            {
                if (representativeStageDefinition == null || representativeStageDefinition.bakedPrefab == null)
                    throw new InvalidOperationException("Representative Stage is missing for Remix geometry fallback.");
                CopyGeometryMaterial("Floor");
                CopyGeometryMaterial("Walls");
            }
            if (environmentArtProfile == null)
                environmentArtProfile = EchoVaultEnvironmentArtProfile.LoadRequired();
            if (stageDecorator == null)
                stageDecorator = GetComponent<EchoVaultStageDecorator>();
            if (stageDecorator == null)
                stageDecorator = gameObject.AddComponent<EchoVaultStageDecorator>();
            EchoVaultDecorationReport decoration = stageDecorator.Decorate(currentStage, environmentArtProfile);
            Debug.Log(
                "[M8-ENV] PASS count=" + decoration.DecorationCount +
                " renderers=" + decoration.RendererCount +
                " signature=" + decoration.Signature,
                this);
        }

        // 지정 Geometry Renderer의 대표 재질을 복사하고 런타임 충돌 메시가 활성인지 확인합니다.
        private void CopyGeometryMaterial(string objectName)
        {
            Renderer runtimeRenderer = FindNamedComponent<Renderer>(currentStage.Root, objectName);
            Renderer representativeRenderer = FindNamedComponent<Renderer>(
                representativeStageDefinition.bakedPrefab,
                objectName);
            if (runtimeRenderer == null || representativeRenderer == null)
                throw new InvalidOperationException("Stage geometry renderer is missing: " + objectName);
            runtimeRenderer.sharedMaterials = representativeRenderer.sharedMaterials;
            MeshCollider collider = runtimeRenderer.GetComponent<MeshCollider>();
            if (collider == null || collider.sharedMesh == null)
                throw new InvalidOperationException("Runtime geometry collider is missing: " + objectName);
            collider.enabled = true;
        }

        // 계층에서 정확한 이름의 첫 Component를 반환합니다.
        private static T FindNamedComponent<T>(GameObject root, string objectName) where T : Component
        {
            if (root == null)
                return null;
            T[] components = root.GetComponentsInChildren<T>(true);
            for (int index = 0; index < components.Length; index++)
            {
                if (components[index] != null && components[index].name == objectName)
                    return components[index];
            }
            return null;
        }

        // 현재 Binder에서 Content Key의 첫 인스턴스를 반환합니다.
        private DungeonSpawnIdentity FirstByContentKey(string contentKey)
        {
            IReadOnlyList<DungeonSpawnIdentity> identities = contentBinder.FindByContentKey(contentKey);
            return identities.Count > 0 ? identities[0] : null;
        }

        // 실제 임무 완료를 한 번만 영구 진행도에 반영합니다.
        private void HandleMissionCompleted(MissionFinalChoice choice)
        {
            if (completionRecorded || choice == MissionFinalChoice.None)
                return;
            completionRecorded = true;
            EchoVaultRunProgression.RecordCompletion(activeRunKind);
        }

        // MissionDirector가 준비된 뒤 완료 이벤트를 한 번만 구독합니다.
        private void SubscribeMissionCompletion()
        {
            if (missionCompletionSubscribed)
                return;
            missionDirector = MissionDirector.Instance != null
                ? MissionDirector.Instance
                : FindAnyObjectByType<MissionDirector>();
            if (missionDirector == null)
                return;
            missionDirector.MissionCompleted += HandleMissionCompleted;
            missionCompletionSubscribed = true;
        }

        // Scene 해제 시 진행도 완료 이벤트 구독을 정리합니다.
        private void UnsubscribeMissionCompletion()
        {
            if (!missionCompletionSubscribed || missionDirector == null)
                return;
            missionDirector.MissionCompleted -= HandleMissionCompleted;
            missionCompletionSubscribed = false;
        }

        // Bootstrap이 생성한 ScriptableObject를 Editor와 Player 수명 규칙에 맞게 해제합니다.
        private void ReleaseRemixRuntimeAssets()
        {
            DestroyRuntimeObject(runtimeRemixDefinition);
            DestroyRuntimeObject(runtimeRemixPlanner);
            DestroyRuntimeObject(runtimeRemixRecipe);
            runtimeRemixDefinition = null;
            runtimeRemixPlanner = null;
            runtimeRemixRecipe = null;
        }

        // Play 중에는 지연 파괴하고 EditMode 구성에서는 즉시 파괴합니다.
        private static void DestroyRuntimeObject(UnityEngine.Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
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
            if (stageDecorator == null)
                stageDecorator = GetComponent<EchoVaultStageDecorator>();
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

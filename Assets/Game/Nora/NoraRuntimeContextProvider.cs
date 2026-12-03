using System;
using System.Collections.Generic;
using System.Globalization;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraRuntimeContextProvider : NpcContextProviderBehaviour
    {
        public const string RuntimeSnapshotFactId = "runtime_snapshot";

        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private PlayerDroneController player;
        [SerializeField] private DungeonStageBootstrap stageBootstrap;

        public NoraGameContextSnapshot LastCapturedSnapshot { get; private set; }

        // Scene Builder와 마이그레이션이 현재 게임 상태의 권한 소유자를 명시적으로 연결하게 합니다.
        public void Configure(
            MissionDirector mission,
            PlayerDroneController playerController,
            DungeonStageBootstrap bootstrap)
        {
            missionDirector = mission;
            player = playerController;
            stageBootstrap = bootstrap;
        }

        // AI Character Kit V4가 요청을 보내기 직전에 읽을 불변 관찰 사실을 현재 장면에서 수집합니다.
        public override IReadOnlyList<NpcContextFact> CaptureFacts()
        {
            ResolveReferences();
            NoraGameContextSnapshot snapshot = NoraGameContextSnapshot.Capture(
                missionDirector,
                player,
                stageBootstrap);
            LastCapturedSnapshot = snapshot;
            return CreateFacts(snapshot);
        }

        // 테스트와 지연 Action 검증이 동일한 상태 스냅샷을 공식 V4 관찰 사실로 변환하게 합니다.
        public static IReadOnlyList<NpcContextFact> CreateFacts(
            NoraGameContextSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            var facts = new List<NpcContextFact>
            {
                Observation(
                    RuntimeSnapshotFactId,
                    CreateSnapshotStatement(snapshot.snapshotId),
                    100),
                Observation(
                    "player_health",
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "플레이어 드론의 현재 체력은 {0:0.#}/{1:0.#}이며 생존 상태는 {2}이다.",
                        snapshot.health,
                        snapshot.maxHealth,
                        snapshot.alive ? "정상" : "파괴"),
                    100),
                Observation(
                    "mission_status",
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "현재 Mission Phase는 {0}이고 임무 실패 여부는 {1}이다.",
                        snapshot.missionPhase,
                        KoreanBoolean(snapshot.missionFailed)),
                    100),
                Observation(
                    "relay_progress",
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "전력 중계기는 현재 {0}/{1}개 복구되었다.",
                        snapshot.relaysRestored,
                        snapshot.relaysRequired),
                    100),
                Observation("escape_status", CreateEscapeStatement(snapshot), 100),
                Observation(
                    "next_objective",
                    CreateObjectiveStatement(snapshot),
                    100),
                Observation(
                    "core_status",
                    "에코 코어 존재 여부는 " + KoreanBoolean(snapshot.coreExists) +
                    "이고 회수 여부는 " + KoreanBoolean(snapshot.coreAcquired) + "이다.",
                    96),
                Observation(
                    "weapon_status",
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "드론 펄스 무기의 현재 열은 {0}%이며 과열은 {1}, 발사 가능은 {2}이다.",
                        snapshot.weaponHeatPercent,
                        KoreanBoolean(snapshot.weaponOverheated),
                        KoreanBoolean(snapshot.weaponReady)),
                    94),
                Observation(
                    "ability_status",
                    "현재 대시 사용 가능은 " + KoreanBoolean(snapshot.dashReady) +
                    "이고 스캔 사용 가능은 " + KoreanBoolean(snapshot.scanReady) + "이다.",
                    92),
                Observation(
                    "emergency_gate_status",
                    CreateEmergencyGateStatement(snapshot),
                    90),
                Observation(
                    "run_status",
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "현재 런은 {0}, 난이도 Tier는 {1}, Seed는 {2}, 최종 Blueprint hash는 {3}이다.",
                        snapshot.runKind,
                        snapshot.difficultyTier,
                        snapshot.runSeed,
                        snapshot.finalBlueprintHash),
                    72),
                Observation(
                    "active_threats",
                    CreateThreatStatement(),
                    68),
                Observation(
                    "nora_action_budget",
                    CreateActionBudgetStatement(),
                    86)
            };
            return facts.AsReadOnly();
        }

        // Backend 응답에 포함된 런타임 식별자가 현재 권한 상태와 같은지 비교합니다.
        public static bool MatchesCurrentState(
            NpcGroundingSnapshot grounding,
            MissionDirector mission,
            PlayerDroneController playerController,
            DungeonStageBootstrap bootstrap)
        {
            if (grounding == null || grounding.IsEmpty)
                return true;

            string expectedStatement = string.Empty;
            for (int index = 0; index < grounding.Facts.Count; index++)
            {
                NpcContextFact fact = grounding.Facts[index];
                if (string.Equals(fact.FactId, RuntimeSnapshotFactId, StringComparison.Ordinal))
                {
                    expectedStatement = fact.Statement;
                    break;
                }
            }
            if (string.IsNullOrEmpty(expectedStatement))
                return true;

            NoraGameContextSnapshot current = NoraGameContextSnapshot.Capture(
                mission,
                playerController,
                bootstrap);
            return string.Equals(
                expectedStatement,
                CreateSnapshotStatement(current.snapshotId),
                StringComparison.Ordinal);
        }

        // 공식 V4 fact 생성 시 모든 런타임 값에 Observation 종류를 일관되게 부여합니다.
        private static NpcContextFact Observation(
            string factId,
            string statement,
            int priority)
        {
            return new NpcContextFact(
                factId,
                NpcContextFactKind.Observation,
                statement,
                priority);
        }

        // 다음 목표 이름, 실제 존재 여부, Stable ID와 현재 거리를 하나의 제한된 사실로 만듭니다.
        private static string CreateObjectiveStatement(NoraGameContextSnapshot snapshot)
        {
            string statement = "현재 다음 목표는 '" + snapshot.nextObjective + "'이다.";
            if (!snapshot.hasNextObjective)
                return statement + " 현재 위치를 표시할 월드 목표는 없다.";

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} 목표 Stable ID는 {1}이고 드론에서 {3} 약 {2:0.#}m 떨어져 있다.",
                statement,
                snapshot.nextObjectiveStableId,
                snapshot.nextObjectiveDistanceMeters,
                snapshot.nextObjectiveDistanceIsRoute ? "이동 경로 기준" : "직선 거리 기준");
        }

        // 계속 변하는 시간은 요청 당시 관찰로 전달하고 실제 실패 원인과 자동 경로를 함께 설명합니다.
        private static string CreateEscapeStatement(NoraGameContextSnapshot snapshot)
        {
            if (!snapshot.escapePrepared) return "현재 장면에는 제한 시간 탈출이 준비되지 않았다.";
            return string.Format(CultureInfo.InvariantCulture,
                "탈출 활성={0}, 총 {1:0}초, 질문 시점 잔여 약 {2:0}초. 경보={3}, 실패 원인={4}. " +
                "자동 경로 유효={5}, 이동 경로 거리 약 {6:0.#}m. 통신·응답 대기 중에도 시간이 흐른다. " +
                "시간·거리는 질문 시점 기준임을 밝히고 짧게 답한다. 추가 증원은 없다.",
                KoreanBoolean(snapshot.escapeActive), snapshot.escapeTotalSeconds, snapshot.escapeRemainingSeconds,
                snapshot.escapeUrgency, snapshot.failureReason, KoreanBoolean(snapshot.escapeRouteValid), snapshot.escapeRouteDistanceMeters);
        }

        // 현재 Stage의 비상문 존재·개방·거리 값을 하나의 관찰 사실로 만듭니다.
        private static string CreateEmergencyGateStatement(NoraGameContextSnapshot snapshot)
        {
            if (!snapshot.emergencyGateExists)
                return "현재 Stage에는 NORA가 우회 개방할 비상문이 없다.";

            return string.Format(
                CultureInfo.InvariantCulture,
                "현재 비상문은 {0} 있고 상태는 {1}이며 드론에서 약 {2:0.#}m 떨어져 있다.",
                snapshot.emergencyGateExists ? "존재하고" : "존재하지 않고",
                snapshot.emergencyGateOpen ? "열림" : "닫힘",
                snapshot.emergencyGateDistanceMeters);
        }

        // 현재 활성화된 두 적 종류와 폭발 전력 셀 수를 대화용 위협 요약으로 만듭니다.
        private static string CreateThreatStatement()
        {
            int turrets = UnityEngine.Object.FindObjectsByType<SecurityTurret>().Length;
            int orbs = UnityEngine.Object.FindObjectsByType<PatrolOrb>().Length;
            int powerCells = UnityEngine.Object.FindObjectsByType<ExplosivePowerCell>().Length;
            return string.Format(
                CultureInfo.InvariantCulture,
                "현재 활성 위협은 보안 포탑 {0}개, 순찰 오브 {1}개이며 파괴 가능한 폭발 전력 셀은 {2}개이다.",
                turrets,
                orbs,
                powerCells);
        }

        // 소비자 Handler가 소유하는 제한 행동의 실제 남은 횟수를 대화용 사실로 만듭니다.
        private static string CreateActionBudgetStatement()
        {
            NoraRevealNearestRelayHandler reveal =
                UnityEngine.Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            NoraOpenEmergencyGateHandler gate =
                UnityEngine.Object.FindAnyObjectByType<NoraOpenEmergencyGateHandler>();
            NoraEmergencyRepairHandler repair =
                UnityEngine.Object.FindAnyObjectByType<NoraEmergencyRepairHandler>();
            int revealRemaining = reveal != null ? reveal.RemainingUses : 0;
            int gateRemaining = gate != null ? gate.RemainingUses : 0;
            int repairRemaining = repair != null ? repair.RemainingUses : 0;
            return string.Format(
                CultureInfo.InvariantCulture,
                "NORA 제한 행동의 현재 남은 횟수는 목표 위치 표시 {0}회, 비상문 우회 {1}회, 긴급 수리 {2}회이다. 실제 실행 가능 여부는 Unity가 다시 판정한다.",
                revealRemaining,
                gateRemaining,
                repairRemaining);
        }

        // 지연 응답 검증에 사용할 불투명 런타임 상태 식별자 문장을 결정적으로 만듭니다.
        private static string CreateSnapshotStatement(string snapshotId)
        {
            return "현재 런타임 상태 식별자는 " + (snapshotId ?? string.Empty) + "이다.";
        }

        // bool 값을 모델이 오해하지 않는 짧은 한국어 사실 값으로 변환합니다.
        private static string KoreanBoolean(bool value)
        {
            return value ? "참" : "거짓";
        }

        // 장면 로드 순서나 재시작 뒤 비어 있는 권한 참조만 현재 활성 객체로 보강합니다.
        private void ResolveReferences()
        {
            if (missionDirector == null)
            {
                missionDirector = MissionDirector.Instance != null
                    ? MissionDirector.Instance
                    : FindAnyObjectByType<MissionDirector>();
            }
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
            if (stageBootstrap == null)
                stageBootstrap = FindAnyObjectByType<DungeonStageBootstrap>();
        }
    }
}

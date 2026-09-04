using System;
using System.Globalization;
using UnityEngine;

namespace CodexRemix1.Game
{
    [CreateAssetMenu(
        fileName = "NoraGameKnowledgeProfile",
        menuName = "Echo Vault/NORA Game Knowledge Profile")]
    public sealed class NoraGameKnowledgeProfile : ScriptableObject
    {
        [SerializeField, TextArea(2, 5)] private string controls =
            "WASD 이동, 마우스 조준, 왼쪽 마우스 버튼 펄스 공격, Space 대시, Q 스캔, E 상호작용, T NORA 통신, Esc 일시정지.";
        [SerializeField, TextArea(2, 5)] private string combat =
            "드론은 장비 장착 없이 펄스를 발사한다. 연속 사격은 열을 올리고 과열 중에는 냉각될 때까지 발사할 수 없다. 대시는 이동과 활성 레이저 통과에 사용하고 펄스 적중은 적을 잠시 경직시킨다.";
        [SerializeField, TextArea(2, 6)] private string enemies =
            "보안 포탑은 시야 안에서 조준선을 예고한 뒤 공격하므로 조준선에서 벗어나거나 펄스로 경직시킨다. 순찰 오브는 가까이 오면 추적해 근접 공격하므로 거리를 벌리고 펄스로 파괴한다. 전력 셀은 파괴 시 주변 대상에게 폭발 피해를 준다.";
        [SerializeField, TextArea(2, 6)] private string mission =
            "필수 순서는 전력 중계기 2개 복구, 에코 코어 회수, 입구 추출 지점 복귀, 코어 전송 또는 폐기 선택이다. 목표 위치 표시는 남은 중계기의 거리와 화면 가장자리 방향 표식을 잠시 공개한다. 비상문 우회는 코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 연다.";
        [SerializeField, TextArea(2, 5)] private string exclusions =
            "이 게임에는 장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령, 점프가 없다. 벽은 통과할 수 없고 NORA는 게임에 없는 기능을 제안하지 않는다.";
        [SerializeField, TextArea(2, 5)] private string responsePolicy =
            "현재 상태 질문은 state 값만 사용한다. state가 세션 기억과 충돌하면 state를 따른다. 행동 Trigger는 사용자 의도가 분명할 때 최대 하나만 반환하고 실제 실행 가능 여부는 Unity CanExecute에 맡긴다.";

        // 프로토타입 규칙 v0.1의 조작, 전투, 적, 임무와 금지 항목을 결정적으로 기록합니다.
        public void ConfigurePrototypeV01()
        {
            controls = "WASD 이동, 마우스 조준, 왼쪽 마우스 버튼 펄스 공격, Space 대시, Q 스캔, E 상호작용, T NORA 통신, Esc 일시정지.";
            combat = "드론은 장비 장착 없이 펄스를 발사한다. 연속 사격은 열을 올리고 과열 중에는 냉각될 때까지 발사할 수 없다. 대시는 이동과 활성 레이저 통과에 사용하고 펄스 적중은 적을 잠시 경직시킨다.";
            enemies = "보안 포탑은 시야 안에서 조준선을 예고한 뒤 공격하므로 조준선에서 벗어나거나 펄스로 경직시킨다. 순찰 오브는 가까이 오면 추적해 근접 공격하므로 거리를 벌리고 펄스로 파괴한다. 전력 셀은 파괴 시 주변 대상에게 폭발 피해를 준다.";
            mission = "필수 순서는 전력 중계기 2개 복구, 에코 코어 회수, 입구 추출 지점 복귀, 코어 전송 또는 폐기 선택이다. 목표 위치 표시는 남은 중계기의 거리와 화면 가장자리 방향 표식을 잠시 공개한다. 비상문 우회는 코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 연다.";
            exclusions = "이 게임에는 장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령, 점프가 없다. 벽은 통과할 수 없고 NORA는 게임에 없는 기능을 제안하지 않는다.";
            responsePolicy = "현재 상태 질문은 state 값만 사용한다. state가 세션 기억과 충돌하면 state를 따른다. 행동 Trigger는 사용자 의도가 분명할 때 최대 하나만 반환하고 실제 실행 가능 여부는 Unity CanExecute에 맡긴다.";
        }

        // 정적 규칙과 한 턴의 동적 상태를 일반 용도의 신뢰 JSON으로 직렬화합니다.
        public string BuildTrustedContext(NoraGameContextSnapshot snapshot)
        {
            return BuildTrustedContext(snapshot, string.Empty);
        }

        // 질문별 필수 사실을 선별해 Backend AI가 새 대사를 생성할 신뢰 JSON으로 직렬화합니다.
        public string BuildTrustedContext(
            NoraGameContextSnapshot snapshot,
            string userText)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));
            var envelope = new NoraTrustedGameContextEnvelope
            {
                rules = new NoraGameRulesSnapshot
                {
                    controls = controls,
                    combat = combat,
                    enemies = enemies,
                    mission = mission,
                    exclusions = exclusions,
                    responsePolicy = responsePolicy
                },
                state = snapshot,
                responseGrounding = CreateResponseGrounding(userText, snapshot)
            };
            return JsonUtility.ToJson(envelope);
        }

        // 사용자 질문에 관련된 권한 사실만 강조하되 최종 문장은 Backend AI가 작성하도록 지시합니다.
        private NoraResponseGrounding CreateResponseGrounding(
            string userText,
            NoraGameContextSnapshot state)
        {
            var grounding = new NoraResponseGrounding
            {
                directive =
                    "rules와 state를 근거로 NORA의 새로운 대답을 생성한다. " +
                    "고정 문구나 Mock 응답을 반환하지 않고, 게임에 없는 시스템을 추측하지 않는다.",
                forbiddenClaims = new[]
                {
                    "state에 값이 있는데 현재 상태를 확인할 수 없다고 말하지 않는다.",
                    "플레이어에게 HUD나 화면을 대신 확인하라고 떠넘기지 않는다.",
                    "장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령 또는 점프를 제안하지 않는다.",
                    "완료된 목표를 다음 목표로 다시 제시하지 않는다."
                }
            };
            if (string.IsNullOrWhiteSpace(userText))
                return grounding;

            string query = userText.Trim().ToLowerInvariant();
            if (ContainsAny(query, "표시", "마커", "mark")
                && ContainsAny(query, "중계기", "목표", "relay", "objective"))
            {
                grounding.topic = "action_request_reveal_objective";
                grounding.directive =
                    "사용자의 위치 표시 의도를 자연스럽게 확인한다. 실제 성공을 미리 단정하지 말고 " +
                    "matchedTriggerIds로 요청하며, Unity가 별도 결과를 표시한다.";
                grounding.requiredFacts = CreateObjectiveFacts(state);
                return grounding;
            }

            if (ContainsAny(query, "체력", "내 상태", "기체 상태", "health", "hp"))
            {
                grounding.topic = "current_player_status";
                grounding.directive =
                    "현재 기체 상태를 직접 답한다. requiredFacts의 정확한 수치와 준비 상태를 사용하고 " +
                    "상태를 볼 수 없다는 표현은 금지한다.";
                grounding.requiredFacts = new[]
                {
                    "현재 체력=" + FormatNumber(state.health),
                    "최대 체력=" + FormatNumber(state.maxHealth),
                    "생존=" + state.alive,
                    "무기 열=" + state.weaponHeatPercent + "%",
                    "과열=" + state.weaponOverheated,
                    "발사 가능=" + state.weaponReady,
                    "대시 준비=" + state.dashReady,
                    "스캔 준비=" + state.scanReady
                };
                return grounding;
            }

            if (ContainsAny(query, "다음 목표", "뭐 해야", "무엇을 해야", "진행 목표", "next objective"))
            {
                grounding.topic = "current_objective";
                grounding.directive =
                    "현재 Mission Phase에 맞는 다음 목표를 직접 답한다. 완료된 중계기를 반복하지 말고 " +
                    "requiredFacts의 목표와 진행도를 우선한다.";
                grounding.requiredFacts = CreateObjectiveFacts(state);
                return grounding;
            }

            if (ContainsAny(query, "공격", "사격", "쏘", "포탑", "오브", "적", "attack", "shoot", "turret", "orb", "enemy"))
            {
                grounding.topic = "combat_and_enemies";
                grounding.directive =
                    "ECHO VAULT의 실제 공격 조작과 적 대응만 설명한다. 현실의 총기나 일반 슈터 관례를 " +
                    "추가하지 말고 requiredFacts를 짧게 종합한다.";
                grounding.requiredFacts = new[]
                {
                    "플레이어 공격 입력=왼쪽 마우스 버튼",
                    "플레이어 공격=장비 없이 펄스 발사",
                    "연속 사격=열 증가, 과열 중 발사 불가",
                    "펄스 적중=적을 잠시 경직",
                    "보안 포탑=예고 조준선에서 이탈하거나 펄스로 경직",
                    "순찰 오브=거리를 벌리고 펄스로 파괴",
                    "전력 셀=파괴 시 주변 대상에 폭발 피해"
                };
                return grounding;
            }

            if (ContainsAny(query, "대시", "dash"))
            {
                grounding.topic = "dash";
                grounding.directive = "실제 대시 입력, 용도와 현재 준비 상태를 requiredFacts로 답한다.";
                grounding.requiredFacts = new[]
                {
                    "대시 입력=Space",
                    "대시 용도=이동 및 활성 레이저 통과",
                    "현재 대시 준비=" + state.dashReady
                };
                return grounding;
            }

            if (ContainsAny(query, "스캔", "scan"))
            {
                grounding.topic = "scan";
                grounding.directive = "실제 스캔 입력, 용도와 현재 준비 상태를 requiredFacts로 답한다.";
                grounding.requiredFacts = new[]
                {
                    "스캔 입력=Q",
                    "스캔 용도=주변 목표와 위협을 잠시 강조",
                    "현재 스캔 준비=" + state.scanReady
                };
                return grounding;
            }

            if (ContainsAny(query, "상호작용", "interaction", "interact", "중계기 복구", "코어 회수"))
            {
                grounding.topic = "interaction";
                grounding.directive = "실제 상호작용 입력과 현재 목표를 requiredFacts로 답한다.";
                grounding.requiredFacts = new[]
                {
                    "상호작용 입력=대상 가까이에서 E",
                    "현재 목표=" + state.nextObjective,
                    "Mission Phase=" + state.missionPhase
                };
                return grounding;
            }

            if (ContainsAny(query, "비상문", "우회", "emergency gate", "bypass"))
            {
                grounding.topic = "emergency_gate";
                grounding.directive = "비상문 기능과 현재 문 상태를 requiredFacts에 맞춰 설명한다.";
                grounding.requiredFacts = new[]
                {
                    "기능=코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 개방",
                    "현재 비상문 존재=" + state.emergencyGateExists,
                    "현재 비상문 개방=" + state.emergencyGateOpen,
                    "현재 비상문 거리=" + FormatNumber(state.emergencyGateDistanceMeters) + "m"
                };
                return grounding;
            }

            if (ContainsAny(query, "난이도", "시드", "리믹스", "런 정보", "tier", "seed", "remix"))
            {
                grounding.topic = "run_descriptor";
                grounding.directive = "현재 런 종류, Tier와 Seed를 requiredFacts의 정확한 값으로 답한다.";
                grounding.requiredFacts = new[]
                {
                    "런 종류=" + state.runKind,
                    "난이도 Tier=" + state.difficultyTier,
                    "Seed=" + state.runSeed
                };
            }

            return grounding;
        }

        // 현재 Mission Phase, 진행도와 유효한 다음 목표를 AI가 그대로 따를 필수 사실로 구성합니다.
        private static string[] CreateObjectiveFacts(NoraGameContextSnapshot state)
        {
            return new[]
            {
                "Mission Phase=" + state.missionPhase,
                "중계기 진행=" + state.relaysRestored + "/" + state.relaysRequired,
                "현재 다음 목표=" + state.nextObjective,
                "다음 목표 존재=" + state.hasNextObjective,
                "다음 목표 거리=" + FormatNumber(state.nextObjectiveDistanceMeters) + "m",
                "코어 회수=" + state.coreAcquired
            };
        }

        // 문화권에 흔들리지 않는 짧은 숫자 문자열로 런타임 사실을 기록합니다.
        private static string FormatNumber(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        // 네트워크가 없을 때 자주 묻는 규칙·상태 질문에 현재 스냅샷 기반 답변을 제공합니다.
        public bool TryCreateLocalAnswer(
            string userText,
            NoraGameContextSnapshot state,
            out string answer)
        {
            answer = string.Empty;
            if (state == null || string.IsNullOrWhiteSpace(userText))
                return false;

            string query = userText.Trim().ToLowerInvariant();
            if (ContainsAny(query, "표시", "마커", "mark")
                && ContainsAny(query, "중계기", "목표", "relay", "objective"))
                return false;

            if (ContainsAny(query, "체력", "내 상태", "기체 상태", "health", "hp"))
            {
                answer = string.Format(
                    "현재 체력은 {0:0.#}/{1:0.#}입니다. 무기 열 {2}%{3}, 대시 {4}, 스캔 {5}입니다.",
                    state.health,
                    state.maxHealth,
                    state.weaponHeatPercent,
                    state.weaponOverheated ? " (과열)" : string.Empty,
                    state.dashReady ? "사용 가능" : "재충전 중",
                    state.scanReady ? "사용 가능" : "재충전 중");
                return true;
            }

            if (ContainsAny(query, "다음 목표", "뭐 해야", "무엇을 해야", "진행 목표", "next objective"))
            {
                answer = "다음 목표는 " + state.nextObjective + "입니다.";
                if (state.hasNextObjective)
                    answer += string.Format(" 현재 위치에서 약 {0:0.#}m 떨어져 있습니다.", state.nextObjectiveDistanceMeters);
                return true;
            }

            if (ContainsAny(query, "공격", "사격", "쏘", "attack", "shoot"))
            {
                answer = "마우스로 조준하고 왼쪽 마우스 버튼을 눌러 펄스를 발사하세요. 장비 장착이나 탄약은 없으며, 과열되면 열이 식을 때까지 잠시 발사할 수 없습니다.";
                return true;
            }

            if (ContainsAny(query, "대시", "dash"))
            {
                answer = "Space로 이동 방향 또는 조준 방향으로 대시합니다. 활성 레이저를 통과할 때도 피해를 피할 수 있습니다. 현재 " +
                    (state.dashReady ? "사용 가능합니다." : "재충전 중입니다.");
                return true;
            }

            if (ContainsAny(query, "스캔", "scan"))
            {
                answer = "Q로 주변 목표와 위협을 잠시 강조합니다. 현재 " +
                    (state.scanReady ? "사용 가능합니다." : "재충전 중입니다.");
                return true;
            }

            if (ContainsAny(query, "상호작용", "interaction", "interact", "중계기 복구", "코어 회수"))
            {
                answer = "대상 가까이에서 E를 눌러 중계기를 복구하거나 에코 코어를 회수합니다. 현재 목표는 " + state.nextObjective + "입니다.";
                return true;
            }

            if (ContainsAny(query, "포탑", "오브", "적", "turret", "orb", "enemy"))
            {
                answer = "포탑의 예고 조준선에서 벗어나고 펄스로 경직시키세요. 순찰 오브는 가까이 오면 추적하므로 거리를 벌려 펄스로 파괴할 수 있습니다. 전력 셀 폭발도 주변 적에게 피해를 줍니다.";
                return true;
            }

            if (ContainsAny(query, "비상문", "우회", "emergency gate", "bypass"))
            {
                answer = state.emergencyGateExists
                    ? string.Format(
                        "비상문 우회는 코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 여는 기능입니다. 현재 문은 {0}, 거리는 약 {1:0.#}m입니다.",
                        state.emergencyGateOpen ? "열려 있고" : "닫혀 있고",
                        state.emergencyGateDistanceMeters)
                    : "현재 Stage에는 우회 가능한 비상문이 없습니다.";
                return true;
            }

            if (ContainsAny(query, "난이도", "시드", "리믹스", "런 정보", "tier", "seed", "remix"))
            {
                answer = string.Format(
                    "현재 런은 {0}, 난이도 Tier {1}, Seed {2}입니다.",
                    state.runKind,
                    state.difficultyTier,
                    state.runSeed);
                return true;
            }

            return false;
        }

        // 하나의 질의가 지정된 핵심어 중 하나를 포함하는지 대소문자 변환 후 확인합니다.
        private static bool ContainsAny(string query, params string[] candidates)
        {
            for (int index = 0; index < candidates.Length; index++)
            {
                if (query.IndexOf(candidates[index], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
    }
}

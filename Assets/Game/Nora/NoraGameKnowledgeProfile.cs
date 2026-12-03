using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    [CreateAssetMenu(
        fileName = "NoraGameKnowledgeProfile",
        menuName = "Echo Vault/NORA Game Knowledge Profile")]
    public sealed class NoraGameKnowledgeProfile : ScriptableObject
    {
        public const string EscapeRules = "코어 회수 시 봉쇄 타이머 시작(대표 90초, Remix는 닫힌 문 복귀 거리로 산정). 청록 탈출 경로는 자동 안내다. 0초는 체력 무관 즉시 실패·동일 임무 재시작. 추출 후 최종 선택은 무제한. 통신 중 시간 진행, 메뉴·포커스 정지는 중단. 추가 증원은 없다.";
        [SerializeField, TextArea(3, 8)] private string escape = EscapeRules;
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

        public string Controls { get { return controls; } }
        public string Combat { get { return combat; } }
        public string Enemies { get { return enemies; } }
        public string Mission { get { return mission + " " + escape; } }
        public string Exclusions { get { return exclusions; } }
        public string ResponsePolicy { get { return responsePolicy; } }

        // 프로토타입 규칙 v0.1의 조작, 전투, 적, 임무와 금지 항목을 결정적으로 기록합니다.
        public void ConfigurePrototypeV01()
        {
            escape = EscapeRules;
            controls = "WASD 이동, 마우스 조준, 왼쪽 마우스 버튼 펄스 공격, Space 대시, Q 스캔, E 상호작용, T NORA 통신, Esc 일시정지.";
            combat = "드론은 장비 장착 없이 펄스를 발사한다. 연속 사격은 열을 올리고 과열 중에는 냉각될 때까지 발사할 수 없다. 대시는 이동과 활성 레이저 통과에 사용하고 펄스 적중은 적을 잠시 경직시킨다.";
            enemies = "보안 포탑은 시야 안에서 조준선을 예고한 뒤 공격하므로 조준선에서 벗어나거나 펄스로 경직시킨다. 순찰 오브는 가까이 오면 추적해 근접 공격하므로 거리를 벌리고 펄스로 파괴한다. 전력 셀은 파괴 시 주변 대상에게 폭발 피해를 준다.";
            mission = "필수 순서는 전력 중계기 2개 복구, 에코 코어 회수, 입구 추출 지점 복귀, 코어 전송 또는 폐기 선택이다. 목표 위치 표시는 남은 중계기의 거리와 화면 가장자리 방향 표식을 잠시 공개한다. 비상문 우회는 코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 연다.";
            exclusions = "이 게임에는 장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령, 점프가 없다. 벽은 통과할 수 없고 NORA는 게임에 없는 기능을 제안하지 않는다.";
            responsePolicy = "현재 상태 질문은 state 값만 사용한다. state가 세션 기억과 충돌하면 state를 따른다. 행동 Trigger는 사용자 의도가 분명할 때 최대 하나만 반환하고 실제 실행 가능 여부는 Unity CanExecute에 맡긴다.";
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
            if (ContainsAny(query, "남은 시간", "몇 초", "봉쇄", "탈출"))
            {
                answer = state.missionFailed && state.failureReason == "EscapeTimeout"
                    ? "시설이 봉쇄되어 추출 연결이 차단됐습니다. 같은 임무를 처음부터 다시 시작할 수 있습니다."
                    : state.escapeActive
                        ? string.Format("질문 시점 기준 약 {0:0}초 남았습니다. 청록색 탈출 경로를 따라 입구 추출 지점으로 복귀하세요.", state.escapeRemainingSeconds)
                        : "현재 목표는 " + state.nextObjective + "입니다. 코어 회수 후에는 봉쇄 전에 입구 추출 지점에 도달해야 합니다.";
                return true;
            }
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

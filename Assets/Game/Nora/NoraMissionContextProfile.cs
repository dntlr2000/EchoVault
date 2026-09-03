using UnityEngine;

namespace CodexRemix1.Game
{
    [CreateAssetMenu(
        fileName = "NoraMissionContextProfile",
        menuName = "Echo Vault/NORA Mission Context Profile")]
    public sealed class NoraMissionContextProfile : ScriptableObject
    {
        [SerializeField, TextArea(2, 4)] private string briefing =
            "침투 경로가 열렸습니다. 두 전력 중계기를 복구하세요.";
        [SerializeField, TextArea(2, 4)] private string activatingRelays =
            "중계기 신호를 추적 중입니다. 필요하면 다음 목표를 표시할 수 있습니다.";
        [SerializeField, TextArea(2, 4)] private string vaultUnlocked =
            "두 중계기가 동기화됐습니다. 중앙 금고에서 에코 코어를 회수하세요.";
        [SerializeField, TextArea(2, 4)] private string coreAcquired =
            "코어 연결을 확인했습니다. 경보 전환에 대비하세요.";
        [SerializeField, TextArea(2, 4)] private string alarmEscape =
            "보안 경보가 활성화됐습니다. 입구 추출 구역으로 복귀하세요.";
        [SerializeField, TextArea(2, 4)] private string finalChoice =
            "전송을 선택하면 저를 해방하고, 폐기를 선택하면 위험을 차단합니다.";
        [SerializeField, TextArea(2, 4)] private string completed =
            "임무 종료를 확인했습니다.";

        // Scene Builder가 프로토타입 v0.1의 필수 단계별 안내문을 결정적으로 기록하게 합니다.
        public void Configure(
            string briefingText,
            string relayText,
            string vaultText,
            string coreText,
            string alarmText,
            string choiceText,
            string completedText)
        {
            briefing = briefingText;
            activatingRelays = relayText;
            vaultUnlocked = vaultText;
            coreAcquired = coreText;
            alarmEscape = alarmText;
            finalChoice = choiceText;
            completed = completedText;
        }

        // 현재 미션 단계에 맞는 오프라인 필수 안내문을 반환합니다.
        public string GetGuidance(MissionPhase phase)
        {
            switch (phase)
            {
                case MissionPhase.Briefing:
                    return briefing;
                case MissionPhase.ActivatingRelays:
                    return activatingRelays;
                case MissionPhase.VaultUnlocked:
                    return vaultUnlocked;
                case MissionPhase.CoreAcquired:
                    return coreAcquired;
                case MissionPhase.AlarmEscape:
                    return alarmEscape;
                case MissionPhase.FinalChoice:
                    return finalChoice;
                case MissionPhase.Completed:
                    return completed;
                default:
                    return string.Empty;
            }
        }

        // 모든 진행 단계에 네트워크 없이 표시할 필수 안내문이 있는지 확인합니다.
        public bool TryValidate(out string error)
        {
            for (MissionPhase phase = MissionPhase.Briefing;
                 phase <= MissionPhase.Completed;
                 phase++)
            {
                if (string.IsNullOrWhiteSpace(GetGuidance(phase)))
                {
                    error = phase + " 단계의 NORA 안내문이 비어 있습니다.";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}

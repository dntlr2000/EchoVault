namespace CodexRemix1.Game
{
    public static class NoraActionIds
    {
        public const string RevealNearestRelay = "reveal_nearest_relay";
        public const string OpenEmergencyGate = "open_emergency_gate";
        public const string EmergencyRepair = "emergency_repair";

        public const string RevealNearestRelayText = "다음 중계기 표시";
        public const string OpenEmergencyGateText = "비상문 열기";
        public const string EmergencyRepairText = "긴급 수리";

        // Action ID에 대응하는 Mock의 정확 일치용 빠른 명령 문구를 반환합니다.
        public static bool TryGetQuickCommandText(string actionId, out string commandText)
        {
            switch (actionId)
            {
                case RevealNearestRelay:
                    commandText = RevealNearestRelayText;
                    return true;
                case OpenEmergencyGate:
                    commandText = OpenEmergencyGateText;
                    return true;
                case EmergencyRepair:
                    commandText = EmergencyRepairText;
                    return true;
                default:
                    commandText = string.Empty;
                    return false;
            }
        }
    }
}

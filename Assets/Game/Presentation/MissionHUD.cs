using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionHUD : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.018f, 0.043f, 0.063f, 0.97f);
        private static readonly Color PanelBorderColor = new Color(0.22f, 0.78f, 0.94f, 0.95f);
        private static readonly Color BarBackgroundColor = new Color(0.008f, 0.018f, 0.026f, 1f);
        private static readonly Color HealthColor = new Color(0.12f, 1f, 0.42f, 1f);
        private static readonly Color HeatReadyColor = new Color(0.08f, 0.9f, 1f, 1f);
        private static readonly Color HeatBlockedColor = new Color(1f, 0.18f, 0.12f, 1f);
        private static readonly Color DashColor = new Color(0.28f, 0.64f, 1f, 1f);
        private static readonly Color ButtonColor = new Color(0.06f, 0.22f, 0.3f, 1f);
        private static readonly Color ButtonHoverColor = new Color(0.09f, 0.38f, 0.48f, 1f);

        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private GameFlowController gameFlowController;

        private DamageReceiver playerHealth;
        private PlayerDroneController player;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle centeredStyle;
        private GUIStyle valueStyle;
        private GUIStyle buttonStyle;

        // 미션, 게임 흐름과 플레이어 상태 참조를 찾습니다.
        private void Awake()
        {
            ResolveReferences();
        }

        // 즉시 모드 GUI로 목표, 전투 상태와 결과 선택을 표시합니다.
        private void OnGUI()
        {
            EnsureStyles();
            ResolveReferences();
            DrawStatusPanel();

            if (missionDirector == null)
                return;
            if (missionDirector.HasFailed)
                DrawFailurePanel();
            else if (missionDirector.Phase == MissionPhase.FinalChoice)
                DrawChoicePanel();
            else if (missionDirector.Phase == MissionPhase.Completed)
                DrawCompletedPanel();
        }

        // 좌측 상단에 현재 목표와 플레이어 자원 막대를 그립니다.
        private void DrawStatusPanel()
        {
            Rect panel = new Rect(18f, 18f, 392f, 216f);
            DrawPanelBackground(panel);
            GUI.Label(new Rect(34f, 30f, 360f, 28f), "ECHO VAULT — REPRESENTATIVE", titleStyle);
            GUI.Label(new Rect(34f, 62f, 360f, 42f), GetObjectiveText(), bodyStyle);

            float health = playerHealth != null ? playerHealth.NormalizedHealth : 0f;
            float heat = player != null && player.Weapon != null ? player.Weapon.HeatNormalized : 0f;
            float dashCooldown = player != null && player.Dash != null ? player.Dash.CooldownNormalized : 0f;
            DrawBar(new Rect(116f, 112f, 220f, 20f), health, HealthColor, "기체");
            DrawBar(
                new Rect(116f, 140f, 220f, 20f),
                1f - heat,
                heat >= 1f ? HeatBlockedColor : HeatReadyColor,
                "열 여유");
            DrawBar(new Rect(116f, 168f, 220f, 20f), 1f - dashCooldown, DashColor, "대시");

            string prompt = player != null && player.Interactor != null ? player.Interactor.CurrentPrompt : string.Empty;
            if (!string.IsNullOrEmpty(prompt))
                GUI.Label(new Rect(34f, 198f, 360f, 24f), prompt, bodyStyle);
        }

        // 명시적인 고대비 배경, 채움, 테두리와 백분율로 0~1 상태 막대를 그립니다.
        private void DrawBar(Rect rect, float normalized, Color color, string label)
        {
            float clamped = Mathf.Clamp01(normalized);
            GUI.Label(new Rect(rect.x - 82f, rect.y - 1f, 74f, rect.height + 2f), label, bodyStyle);
            DrawSolidRect(rect, BarBackgroundColor);
            Rect fill = new Rect(rect.x + 3f, rect.y + 3f, (rect.width - 6f) * clamped, rect.height - 6f);
            if (fill.width > 0f)
                DrawSolidRect(fill, color);
            DrawOutline(rect, PanelBorderColor, 2f);
            GUI.Label(
                new Rect(rect.x + rect.width + 8f, rect.y - 1f, 48f, rect.height + 2f),
                Mathf.RoundToInt(clamped * 100f) + "%",
                valueStyle);
        }

        // 화면 중앙에 NORA 해방과 코어 폐기 선택 버튼을 표시합니다.
        private void DrawChoicePanel()
        {
            Rect panel = CenteredPanel(520f, 220f);
            DrawPanelBackground(panel);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 24f, panel.width - 40f, 34f), "최종 선택", centeredStyle);
            GUI.Label(
                new Rect(panel.x + 30f, panel.y + 66f, panel.width - 60f, 48f),
                "NORA가 에코 코어를 전송 장치에 넣으라고 요구합니다.",
                centeredStyle);
            if (DrawButton(new Rect(panel.x + 35f, panel.y + 132f, 210f, 52f), "코어 전송\nNORA 해방"))
                missionDirector.ResolveFinalChoice(MissionFinalChoice.ReleaseNora);
            if (DrawButton(new Rect(panel.x + 275f, panel.y + 132f, 210f, 52f), "코어 폐기\n위험 차단"))
                missionDirector.ResolveFinalChoice(MissionFinalChoice.DestroyCore);
        }

        // 실패 안내와 임무 재시작 버튼을 표시합니다.
        private void DrawFailurePanel()
        {
            Rect panel = CenteredPanel(430f, 170f);
            DrawPanelBackground(panel);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 28f, panel.width - 40f, 38f), "드론 신호가 소실되었습니다", centeredStyle);
            if (DrawButton(new Rect(panel.x + 110f, panel.y + 94f, 210f, 48f), "임무 재시작"))
                gameFlowController?.RestartMission();
        }

        // 선택 결과와 다시 플레이 버튼을 표시합니다.
        private void DrawCompletedPanel()
        {
            string result = missionDirector.FinalChoice == MissionFinalChoice.ReleaseNora
                ? "NORA가 시설 밖으로 전송되었습니다."
                : "에코 코어를 폐기해 위험을 차단했습니다.";
            Rect panel = CenteredPanel(480f, 190f);
            DrawPanelBackground(panel);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 25f, panel.width - 40f, 38f), "임무 완료", centeredStyle);
            GUI.Label(new Rect(panel.x + 30f, panel.y + 70f, panel.width - 60f, 42f), result, centeredStyle);
            if (DrawButton(new Rect(panel.x + 135f, panel.y + 125f, 210f, 44f), "다시 플레이"))
                gameFlowController?.RestartMission();
        }

        // 패널의 불투명 배경과 밝은 외곽선을 기본 IMGUI 스킨과 무관하게 그립니다.
        private static void DrawPanelBackground(Rect rect)
        {
            DrawSolidRect(rect, PanelColor);
            DrawOutline(rect, PanelBorderColor, 2f);
        }

        // 마우스 상태가 구분되는 고대비 버튼을 그리고 클릭 여부를 반환합니다.
        private bool DrawButton(Rect rect, string label)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            DrawSolidRect(rect, hovered ? ButtonHoverColor : ButtonColor);
            DrawOutline(rect, PanelBorderColor, 1f);
            return GUI.Button(rect, label, buttonStyle);
        }

        // 흰 텍스처를 지정 색으로 칠해 스킨에 영향받지 않는 단색 사각형을 그립니다.
        private static void DrawSolidRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = previous;
        }

        // 네 개의 얇은 단색 사각형으로 지정 영역의 외곽선을 그립니다.
        private static void DrawOutline(Rect rect, Color color, float thickness)
        {
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolidRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        // 현재 미션 단계에 대응하는 한국어 목표 문구를 만듭니다.
        private string GetObjectiveText()
        {
            if (missionDirector == null)
                return "미션 시스템을 찾는 중...";
            if (missionDirector.HasFailed)
                return "임무 실패";

            switch (missionDirector.Phase)
            {
                case MissionPhase.Briefing:
                    return "NORA: 두 전력 중계기를 복구하고 에코 코어를 회수하세요.";
                case MissionPhase.ActivatingRelays:
                    return $"전력 중계기 복구 {missionDirector.ActivatedRelayCount}/{missionDirector.RequiredRelayCount}";
                case MissionPhase.VaultUnlocked:
                    return "중앙 금고에서 에코 코어를 회수하세요.";
                case MissionPhase.CoreAcquired:
                case MissionPhase.AlarmEscape:
                    return "경보 발생 — 입구의 추출 구역으로 복귀하세요.";
                case MissionPhase.FinalChoice:
                    return "에코 코어의 운명을 선택하세요.";
                case MissionPhase.Completed:
                    return "임무 완료";
                default:
                    return string.Empty;
            }
        }

        // 화면 중앙 기준의 패널 사각형을 계산합니다.
        private static Rect CenteredPanel(float width, float height)
        {
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        // 해상도에 맞는 IMGUI 스타일을 한 번 생성합니다.
        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = new Color(0.48f, 0.92f, 1f, 1f);
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.92f, 0.98f, 1f, 1f);
            centeredStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            centeredStyle.normal.textColor = Color.white;
            valueStyle = new GUIStyle(bodyStyle)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            buttonStyle.normal.background = null;
            buttonStyle.hover.background = null;
            buttonStyle.active.background = null;
            buttonStyle.focused.background = null;
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
            buttonStyle.focused.textColor = Color.white;
        }

        // 비어 있거나 장면 재로드로 사라진 상태 참조를 다시 찾습니다.
        private void ResolveReferences()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (gameFlowController == null)
                gameFlowController = FindAnyObjectByType<GameFlowController>();
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
            if (playerHealth == null && player != null)
                playerHealth = player.GetComponent<DamageReceiver>();
        }
    }
}

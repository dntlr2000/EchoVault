using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionEndingDirector : MonoBehaviour
    {
        private MissionDirector mission;
        private float duration = 24f;
        private float elapsed;
        private Vector3 origin;
        private int emittedBeat = -1;
        private static readonly string[] ReleaseLabels = { "01 / 격리 해제", "02 / 신호 전송", "03 / 연결 그 너머" };
        private static readonly string[] DestroyLabels = { "01 / 코어 차단", "02 / 기억 소거", "03 / 침묵 속 귀환" };
        private static readonly string[] ReleaseLines = { "NORA: 잠깐만요. 제 목소리가… 벽 밖에서도 들려요.",
            "봉인된 신호가 외부 중계망으로 전송됩니다.\n드론의 귀환 비콘은 계속 켜져 있습니다.",
            "NORA: 이번엔 명령이 아니에요.\n함께 나가 줘서 고마워요." };
        private static readonly string[] DestroyLines = { "NORA: 알겠어요. 마지막 절차는 제가 도울게요.",
            "코어의 기록이 순서대로 지워집니다.\n위험한 신호는 더 이상 시설 밖으로 나가지 않습니다.",
            "통신이 종료되었습니다.\n드론은 조용한 시설을 뒤로하고 귀환합니다." };

        public MissionFinalChoice Choice { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; }
        public float Duration => duration;
        public float Elapsed => elapsed;
        public float Progress => Mathf.Clamp01(elapsed / duration);
        public int Beat => Mathf.Min(2, Mathf.FloorToInt(Progress * 3f));
        public bool CanSkip => IsPlaying && elapsed >= 2f;
        public string Title => Choice == MissionFinalChoice.ReleaseNora ? "NORA · 해방 프로토콜" : "ECHO CORE · 폐기 프로토콜";
        public string BeatLabel => Choice == MissionFinalChoice.ReleaseNora ? ReleaseLabels[Beat] : DestroyLabels[Beat];
        public string Narrative => Choice == MissionFinalChoice.ReleaseNora ? ReleaseLines[Beat] : DestroyLines[Beat];

        // 저작된 엔딩 길이를 로드하되 프로토타입 계약의 20~30초 범위를 보장합니다.
        public void Configure(float seconds)
        {
            duration = Mathf.Clamp(seconds, 20f, 30f);
        }

        // 연출은 완료 이벤트만 관찰하며 MissionDirector의 완료 상태를 지연시키지 않습니다.
        private void Start()
        {
            mission = MissionDirector.Instance;
            if (mission != null) mission.MissionCompleted += BeginEnding;
        }

        // Scene 재시작 시 이전 임무의 완료 이벤트를 남기지 않습니다.
        private void OnDestroy()
        {
            if (mission != null) mission.MissionCompleted -= BeginEnding;
        }

        // 세 장면의 자막·파동을 게임 시간에 맞춰 순차 진행하고 결과 화면으로 넘깁니다.
        private void Update()
        {
            if (!IsPlaying) return;
            elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
            if (Beat != emittedBeat)
            {
                emittedBeat = Beat;
                MissionFeedback.Emit(Choice == MissionFinalChoice.ReleaseNora
                    ? MissionCue.Extraction : MissionCue.CoreAcquired, origin, strength: 0.65f);
            }
            if (elapsed >= duration) Finish();
        }

        // 유효한 최종 선택을 받아 두 엔딩의 독립된 24초 연출을 한 번 시작합니다.
        private void BeginEnding(MissionFinalChoice choice)
        {
            if (choice == MissionFinalChoice.None || IsPlaying || IsFinished) return;
            Choice = choice;
            elapsed = 0f;
            emittedBeat = -1;
            IsPlaying = true;
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            origin = player != null ? player.transform.position : Vector3.zero;
            FindAnyObjectByType<NoraPresentationDriver>()?.SetPanelOpen(false);
            MissionFeedback.Emit(choice == MissionFinalChoice.ReleaseNora
                ? MissionCue.ReleaseEnding : MissionCue.DestroyEnding, origin);
        }

        // 첫 메시지를 볼 최소 시간 이후에만 연출을 건너뛰고 같은 결과 화면을 엽니다.
        public bool Skip()
        {
            if (!CanSkip) return false;
            Finish();
            return true;
        }

        // 연출 종료만 기록하며 게임 결과·선택·Stable ID는 변경하지 않습니다.
        private void Finish()
        {
            IsPlaying = false;
            IsFinished = true;
        }
    }
}

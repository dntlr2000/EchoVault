using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    public enum MissionCue
    {
        Pulse, Impact, Dash, Scan, TurretWarning, TurretShot, PowerCellBurst,
        RelayRestored, CoreAcquired, Extraction, PlayerHit, Repair, GateOpen,
        CacheRecovered, UiConfirm, NoraMessage, Failure, ReleaseEnding, DestroyEnding,
        EscapeWarning, EscapeTick
    }

    public readonly struct MissionFeedbackEvent
    {
        public readonly MissionCue Cue;
        public readonly Vector3 Position;
        public readonly Vector3 End;
        public readonly float Strength;

        // 게임 상태를 바꾸지 않는 한 번의 연출 신호와 공간 정보를 보관합니다.
        public MissionFeedbackEvent(MissionCue cue, Vector3 position, Vector3 end, float strength)
        {
            Cue = cue;
            Position = position;
            End = end;
            Strength = strength;
        }
    }

    [DisallowMultipleComponent]
    public sealed class MissionFeedback : MonoBehaviour
    {
        public static MissionFeedback Instance { get; private set; }
        public event Action<MissionFeedbackEvent> Presented;
        public int EventCount { get; private set; }

        // 장면 전용 신호 소유자를 등록하며 중복 설치는 거부합니다.
        private void Awake()
        {
            if (Instance != null && Instance != this)
                throw new InvalidOperationException("A scene may own only one MissionFeedback service.");
            Instance = this;
        }

        // Scene 재시작 시 구독자와 정적 소유권을 함께 정리합니다.
        private void OnDestroy()
        {
            Presented = null;
            if (Instance == this) Instance = null;
        }

        // 승인된 게임 동작의 결과만 선택적 연출 구독자에게 전달합니다.
        public static void Emit(MissionCue cue, Vector3 position, Vector3 end = default, float strength = 1f)
        {
            if (Instance == null) return;
            Instance.EventCount++;
            Instance.Presented?.Invoke(new MissionFeedbackEvent(cue, position, end, strength));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionDirector : MonoBehaviour
    {
        [SerializeField, Min(1)] private int requiredRelayCount = 2;
        [SerializeField] private MissionPhase phase = MissionPhase.Briefing;
        [SerializeField] private MissionFinalChoice finalChoice = MissionFinalChoice.None;

        private readonly HashSet<string> activatedRelayIds = new HashSet<string>(StringComparer.Ordinal);
        private bool failed;

        public static MissionDirector Instance { get; private set; }
        public MissionPhase Phase { get { return phase; } }
        public MissionFinalChoice FinalChoice { get { return finalChoice; } }
        public int ActivatedRelayCount { get { return activatedRelayIds.Count; } }
        public int RequiredRelayCount { get { return requiredRelayCount; } }
        public bool HasFailed { get { return failed; } }
        public MissionFailureReason FailureReason { get; private set; }
        public MissionEscapeController Escape { get; private set; }

        public event Action<MissionPhase> PhaseChanged;
        public event Action<int, int> RelayProgressChanged;
        public event Action<MissionFinalChoice> MissionCompleted;
        public event Action MissionFailed;

        // 장면의 단일 미션 인스턴스를 등록하고 초기 상태를 준비합니다.
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResetMission();
        }

        // 현재 장면이 해제될 때 정적 미션 참조를 정리합니다.
        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // 릴레이 수와 상태를 초기화해 새 임무를 브리핑 단계로 되돌립니다.
        public void ResetMission()
        {
            activatedRelayIds.Clear();
            finalChoice = MissionFinalChoice.None;
            failed = false;
            FailureReason = MissionFailureReason.None;
            SetPhase(MissionPhase.Briefing, true);
            RelayProgressChanged?.Invoke(0, requiredRelayCount);
        }

        // 브리핑 상태를 명시적으로 시작합니다.
        public void BeginMission()
        {
            if (failed || phase == MissionPhase.Completed)
                return;

            SetPhase(MissionPhase.Briefing, true);
        }

        // 브리핑을 마치고 두 중계기를 복구하는 단계로 전환합니다.
        public bool BeginRelayPhase()
        {
            if (failed || phase != MissionPhase.Briefing)
                return false;

            SetPhase(MissionPhase.ActivatingRelays);
            return true;
        }

        // 고유 릴레이 활성화를 기록하고 목표 수에 도달하면 금고를 해제합니다.
        public bool RegisterRelayActivation(string relayId)
        {
            if (failed || phase != MissionPhase.ActivatingRelays || string.IsNullOrWhiteSpace(relayId))
                return false;

            string normalizedId = relayId.Trim();
            if (!activatedRelayIds.Add(normalizedId))
                return false;

            RelayProgressChanged?.Invoke(activatedRelayIds.Count, requiredRelayCount);
            if (activatedRelayIds.Count >= requiredRelayCount)
                SetPhase(MissionPhase.VaultUnlocked);

            return true;
        }

        // 금고가 해제된 상태에서 코어 회수를 기록하고 경보 탈출을 시작합니다.
        public bool AcquireCore()
        {
            if (failed || phase != MissionPhase.VaultUnlocked || (Escape != null && !Escape.CanAcquireCore()))
                return false;

            SetPhase(MissionPhase.CoreAcquired);
            SetPhase(MissionPhase.AlarmEscape);
            return true;
        }

        // 경보 중 출구 도달을 확인하고 최종 선택 단계로 전환합니다.
        public bool BeginFinalChoice()
        {
            if (failed || phase != MissionPhase.AlarmEscape)
                return false;
            if (Escape != null && !Escape.CanExtractNow()) return false;

            SetPhase(MissionPhase.FinalChoice);
            return true;
        }

        // 최종 선택을 한 번만 확정하고 임무를 완료합니다.
        public bool ResolveFinalChoice(MissionFinalChoice choice)
        {
            if (failed || phase != MissionPhase.FinalChoice || choice == MissionFinalChoice.None)
                return false;

            finalChoice = choice;
            SetPhase(MissionPhase.Completed);
            MissionCompleted?.Invoke(choice);
            return true;
        }

        // 기존 사망 호출자의 인자 없는 API를 유지합니다.
        public bool FailMission()
        {
            return FailMission(MissionFailureReason.DroneDestroyed);
        }

        // 첫 실패 원인만 기록하며 반복 실패와 완료 이후 요청을 거부합니다.
        public bool FailMission(MissionFailureReason reason)
        {
            if (failed || phase == MissionPhase.Completed || reason == MissionFailureReason.None)
                return false;

            failed = true;
            FailureReason = reason;
            MissionFailed?.Invoke();
            return true;
        }

        // 동일 미션에 중복 탈출 권한이 설치되지 않도록 수명 소유자를 연결합니다.
        internal void RegisterEscapeController(MissionEscapeController controller)
        {
            if (controller != null && Escape != null && Escape != controller)
                throw new InvalidOperationException("The mission already owns an escape controller.");
            Escape = controller;
        }

        // 테스트와 제작 도구가 목표 릴레이 수를 안전하게 지정할 수 있게 합니다.
        public void ConfigureRequiredRelays(int count)
        {
            requiredRelayCount = Mathf.Max(1, count);
            ResetMission();
        }

        // 상태를 갱신하고 실제 변경이 있을 때 구독자에게 알립니다.
        private void SetPhase(MissionPhase nextPhase, bool forceNotify = false)
        {
            if (!forceNotify && phase == nextPhase)
                return;

            phase = nextPhase;
            PhaseChanged?.Invoke(phase);
        }
    }
}

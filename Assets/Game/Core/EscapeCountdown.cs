using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    public enum EscapeUrgency { None, Alarm, Warning, Critical }

    public sealed class EscapeCountdown
    {
        private double deadline;
        private float stoppedRemaining;
        public float TotalSeconds { get; private set; }
        public bool HasStarted { get; private set; }
        public bool IsRunning { get; private set; }

        // 닫힌 비상문 기준 이동 시간에 회피 여유를 더하고 5초 단위로 올림합니다.
        public static float CalculateDuration(float routeMeters, float moveSpeed)
        {
            if (!float.IsFinite(routeMeters) || routeMeters < 0f || !float.IsFinite(moveSpeed) || moveSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(routeMeters), "Escape distance and speed must be finite and valid.");
            return Mathf.Max(45f, Mathf.Ceil((routeMeters / moveSpeed * 1.6f + 15f) / 5f) * 5f);
        }

        // 새 Stage 또는 임무의 시간 예산을 설정하고 이전 실행을 초기화합니다.
        public void Reset(float totalSeconds)
        {
            if (!float.IsFinite(totalSeconds) || totalSeconds <= 0f)
                throw new ArgumentOutOfRangeException(nameof(totalSeconds));
            TotalSeconds = stoppedRemaining = totalSeconds;
            deadline = 0d;
            HasStarted = IsRunning = false;
        }

        // 같은 임무에서 코어를 중복 획득해도 마감 시간이 늘어나지 않게 한 번만 시작합니다.
        public bool Start(double simulationTime)
        {
            if (HasStarted || TotalSeconds <= 0f) return false;
            deadline = simulationTime + TotalSeconds;
            HasStarted = IsRunning = true;
            return true;
        }

        // 일시정지에 따라 멈추는 시뮬레이션 시계에서 정확한 잔여 시간을 읽습니다.
        public float Remaining(double simulationTime)
        {
            return IsRunning ? (float)Math.Max(0d, deadline - simulationTime) : stoppedRemaining;
        }

        // 추출 또는 실패 시 그 순간의 잔여 시간을 고정합니다.
        public void Stop(double simulationTime)
        {
            stoppedRemaining = Remaining(simulationTime);
            IsRunning = false;
        }

        // 정확한 50%·20% 경계를 포함해 경보 강도를 계산합니다.
        public static EscapeUrgency GetUrgency(float remaining, float total, bool active)
        {
            if (!active || total <= 0f) return EscapeUrgency.None;
            if (remaining <= total * 0.2f) return EscapeUrgency.Critical;
            return remaining <= total * 0.5f ? EscapeUrgency.Warning : EscapeUrgency.Alarm;
        }
    }
}

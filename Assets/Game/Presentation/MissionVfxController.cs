using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionVfxController : MonoBehaviour
    {
        private sealed class EffectSlot
        {
            public LineRenderer line;
            public ParticleSystem particles;
            public MissionFeedbackEvent signal;
            public float elapsed;
            public float duration;
            public Color color;
            public bool active;
        }

        private MissionPresentationProfile profile;
        private EffectSlot[] slots;
        private readonly Dictionary<MissionCue, int> cueCounts = new Dictionary<MissionCue, int>();
        private uint randomState = 0xECA05u;
        private float ambientTimer = 2f;
        private VaultCoreObjective core;
        private PlayerDroneController player;

        public int Capacity => slots != null ? slots.Length : 0;
        public int ActiveCount { get; private set; }
        public int PeakActiveCount { get; private set; }
        public int RecycledCount { get; private set; }
        public int PresentedCount { get; private set; }
        public float LastEffectOpacity { get; private set; }

        // 저작 자산과 고정 크기 풀을 설정해 전투 중 GameObject 생성이 늘어나지 않게 합니다.
        public void Configure(MissionPresentationProfile value)
        {
            if (profile != null) throw new InvalidOperationException("VFX pool is already configured.");
            profile = value != null ? value : throw new ArgumentNullException(nameof(value));
            slots = new EffectSlot[Mathf.Clamp(value.effectPoolSize, 8, 64)];
            for (int index = 0; index < slots.Length; index++) slots[index] = CreateSlot(index);
        }

        // 단일 연출 버스에 연결하고 환경 연출에 필요한 대상만 지연 탐색합니다.
        private void Start()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += Present;
            player = FindAnyObjectByType<PlayerDroneController>();
        }

        // Scene 해제 시 버스 구독을 정리하고 공유 재질은 파괴하지 않습니다.
        private void OnDestroy()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= Present;
        }

        // 활성 효과를 유한 수명으로 진행하고 완료한 슬롯을 재사용 가능한 상태로 돌립니다.
        private void Update()
        {
            if (slots == null) return;
            ActiveCount = 0;
            foreach (EffectSlot slot in slots)
            {
                if (!slot.active) continue;
                slot.elapsed += Time.deltaTime;
                if (slot.elapsed >= slot.duration)
                {
                    slot.active = false;
                    slot.line.enabled = false;
                    slot.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    continue;
                }
                ActiveCount++;
                RenderSlot(slot);
            }
            PeakActiveCount = Mathf.Max(PeakActiveCount, ActiveCount);
            UpdateAmbient();
        }

        // 테스트와 진단이 특정 게임 사건의 실제 연출 수신 횟수를 읽게 합니다.
        public int CountFor(MissionCue cue)
        {
            return cueCounts.TryGetValue(cue, out int count) ? count : 0;
        }

        // 이미 발생한 게임 사건을 색·파동·궤적으로 표현하며 충돌이나 피해는 생성하지 않습니다.
        private void Present(MissionFeedbackEvent signal)
        {
            if (slots == null || signal.Cue == MissionCue.UiConfirm || signal.Cue == MissionCue.NoraMessage ||
                signal.Cue == MissionCue.Failure || signal.Cue == MissionCue.ReleaseEnding ||
                signal.Cue == MissionCue.DestroyEnding || signal.Cue == MissionCue.TurretWarning) return;
            PresentedCount++;
            cueCounts[signal.Cue] = CountFor(signal.Cue) + 1;
            EffectSlot slot = AcquireSlot();
            slot.signal = signal;
            slot.elapsed = 0f;
            slot.duration = Lifetime(signal.Cue);
            slot.color = ColorFor(signal.Cue);
            slot.active = true;
            slot.line.enabled = true;
            slot.line.positionCount = signal.Cue == MissionCue.Pulse || signal.Cue == MissionCue.TurretShot ||
                signal.Cue == MissionCue.Dash ? 2 : 65;
            slot.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            EmitParticles(slot);
            RenderSlot(slot);
            ActiveCount = Mathf.Min(Capacity, ActiveCount + 1);
            PeakActiveCount = Mathf.Max(PeakActiveCount, ActiveCount);
        }

        // 가장 오래 진행된 효과만 교체해 풀 한도를 초과하지 않으며 중요 입력은 계속 반응합니다.
        private EffectSlot AcquireSlot()
        {
            EffectSlot oldest = slots[0];
            foreach (EffectSlot slot in slots)
            {
                if (!slot.active) return slot;
                if (slot.elapsed / slot.duration > oldest.elapsed / oldest.duration) oldest = slot;
            }
            RecycledCount++;
            return oldest;
        }

        // 고정 슬롯은 LineRenderer와 제한된 입자만 가지며 Collider·Light·런타임 재질 복제를 만들지 않습니다.
        private EffectSlot CreateSlot(int index)
        {
            var root = new GameObject("M5_Effect_" + index.ToString("00"));
            root.transform.SetParent(transform, false);
            var line = root.AddComponent<LineRenderer>();
            line.sharedMaterial = profile.beamMaterial;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            var particleRoot = new GameObject("Sparks");
            particleRoot.transform.SetParent(root.transform, false);
            ParticleSystem particles = particleRoot.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 3f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.8f;
            main.startSize = 0.07f;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = profile.particleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return new EffectSlot { line = line, particles = particles };
        }

        // 효과별 유한 수명을 정해 폭발·복구·전송이 서로 다른 속도로 읽히게 합니다.
        private static float Lifetime(MissionCue cue)
        {
            switch (cue)
            {
                case MissionCue.Pulse: return 0.16f;
                case MissionCue.TurretShot: return 0.26f;
                case MissionCue.Dash: return 0.35f;
                case MissionCue.Scan: return 1.2f;
                case MissionCue.RelayRestored: return 2f;
                case MissionCue.CoreAcquired: return 2.2f;
                case MissionCue.Extraction: return 2.8f;
                case MissionCue.PowerCellBurst: return 1f;
                default: return 0.75f;
            }
        }

        // 색뿐 아니라 속도·형태가 다른 상태 신호에 일관된 청록·녹색·경고색을 부여합니다.
        private static Color ColorFor(MissionCue cue)
        {
            switch (cue)
            {
                case MissionCue.TurretShot: return new Color(1f, 0.24f, 0.07f);
                case MissionCue.PlayerHit: return new Color(1f, 0.12f, 0.12f);
                case MissionCue.PowerCellBurst: return new Color(1f, 0.65f, 0.1f);
                case MissionCue.RelayRestored:
                case MissionCue.Repair: return new Color(0.3f, 1f, 0.55f);
                case MissionCue.CoreAcquired: return new Color(0.75f, 0.4f, 1f);
                case MissionCue.CacheRecovered: return new Color(1f, 0.76f, 0.2f);
                default: return new Color(0.25f, 0.88f, 1f);
            }
        }

        // 게임 시간 기반 원·빔·나선의 위치와 감쇠를 계산해 정지 중에는 같은 프레임을 유지합니다.
        private void RenderSlot(EffectSlot slot)
        {
            float progress = Mathf.Clamp01(slot.elapsed / slot.duration);
            PresentationOptions options = GameSessionController.Instance != null
                ? GameSessionController.Instance.Options : PresentationOptions.Default;
            float alpha = (1f - progress) * options.effectIntensity * (options.reduceFlashes ? 0.5f : 0.9f);
            LastEffectOpacity = alpha;
            Color color = slot.color;
            if (slot.signal.Cue != MissionCue.Scan) alpha *= Mathf.Clamp01(slot.signal.Strength);
            color.a = alpha;
            slot.line.startColor = color;
            slot.line.endColor = color;
            slot.line.widthMultiplier = Mathf.Lerp(0.12f, 0.025f, progress);
            Vector3 origin = slot.signal.Position + Vector3.up * 0.12f;
            if (slot.line.positionCount == 2)
            {
                slot.line.SetPosition(0, origin);
                slot.line.SetPosition(1, slot.signal.End + Vector3.up * 0.12f);
                return;
            }
            float radius = slot.signal.Cue == MissionCue.Scan ? Mathf.Lerp(0.3f, Mathf.Max(1f, slot.signal.Strength), progress) :
                slot.signal.Cue == MissionCue.PowerCellBurst ? Mathf.Lerp(0.2f, 4f, Mathf.Sqrt(progress)) :
                slot.signal.Cue == MissionCue.RelayRestored ? Mathf.Lerp(0.4f, 5f, progress) : Mathf.Lerp(0.3f, 2f, progress);
            bool spiral = slot.signal.Cue == MissionCue.CoreAcquired || slot.signal.Cue == MissionCue.Extraction;
            for (int index = 0; index < slot.line.positionCount; index++)
            {
                float t = index / (float)(slot.line.positionCount - 1);
                float angle = t * Mathf.PI * (spiral ? 6f : 2f) + slot.elapsed * (spiral ? 2f : 0f);
                float localRadius = spiral ? radius * (0.65f + 0.12f * Mathf.Sin(t * 20f + slot.elapsed * 3f)) : radius;
                slot.line.SetPosition(index, origin + new Vector3(Mathf.Cos(angle) * localRadius,
                    spiral ? t * 3.5f : 0f, Mathf.Sin(angle) * localRadius));
            }
        }

        // 독립 난수의 짧은 입자 방출로 스파크·전력 복구·전송을 표현해 레벨 생성 난수에 영향이 없습니다.
        private void EmitParticles(EffectSlot slot)
        {
            if (slot.signal.Cue == MissionCue.Scan || slot.signal.Cue == MissionCue.Pulse || slot.signal.Cue == MissionCue.Dash) return;
            PresentationOptions options = GameSessionController.Instance != null
                ? GameSessionController.Instance.Options : PresentationOptions.Default;
            int count = Mathf.RoundToInt((slot.signal.Cue == MissionCue.PowerCellBurst ? 44 : 20) * options.effectIntensity);
            bool rising = slot.signal.Cue == MissionCue.RelayRestored || slot.signal.Cue == MissionCue.Extraction ||
                slot.signal.Cue == MissionCue.CoreAcquired || slot.signal.Cue == MissionCue.Repair;
            bool steam = slot.signal.Cue == MissionCue.Impact && slot.signal.Strength < 0.5f;
            if (steam) { count = Mathf.RoundToInt(10 * options.effectIntensity); rising = true; }
            var size = slot.particles.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, steam ? AnimationCurve.Linear(0f, 0.25f, 1f, 1f) : AnimationCurve.Linear(0f, 1f, 1f, 0f));
            for (int index = 0; index < count; index++)
            {
                float angle = NextUnit() * Mathf.PI * 2f;
                float speed = rising ? 0.45f : 1.5f + NextUnit() * 3f;
                var particle = new ParticleSystem.EmitParams
                {
                    position = slot.signal.Position + new Vector3(Mathf.Cos(angle), 0.2f, Mathf.Sin(angle)) * (rising ? 0.7f : 0.1f),
                    velocity = new Vector3(Mathf.Cos(angle) * speed, rising ? 1.2f + NextUnit() : 0.4f + NextUnit() * 2f, Mathf.Sin(angle) * speed),
                    startLifetime = Mathf.Min(slot.duration, 0.3f + NextUnit() * (rising ? 1.5f : 0.6f)),
                    startSize = steam ? 0.8f : rising ? 0.09f : 0.055f + NextUnit() * 0.05f,
                    startColor = steam ? new Color(0.65f, 0.8f, 0.9f, 0.2f) :
                        new Color(slot.color.r, slot.color.g, slot.color.b, options.reduceFlashes ? 0.35f : 0.7f)
                };
                slot.particles.Emit(particle, 1);
            }
            slot.particles.Play();
            if (steam) slot.line.enabled = false;
        }

        // 화면 가까이에서만 코어 공명과 경보 증기를 저빈도로 방출해 먼 구역의 비용을 제한합니다.
        private void UpdateAmbient()
        {
            if (GameSessionController.IsSimulationSuspended) return;
            ambientTimer -= Time.deltaTime;
            if (ambientTimer > 0f) return;
            ambientTimer = 3f;
            if (core == null) core = FindAnyObjectByType<VaultCoreObjective>();
            if (core != null && !core.IsAcquired && player != null &&
                Vector3.Distance(core.transform.position, player.transform.position) < 16f)
                Present(new MissionFeedbackEvent(MissionCue.CoreAcquired, core.transform.position, default, 0.3f));
            MissionEnvironmentController environment = FindAnyObjectByType<MissionEnvironmentController>();
            if (environment != null && environment.IsAlarmActive && player != null &&
                !(GameSessionController.Instance != null && GameSessionController.Instance.Options.reduceFlashes))
                Present(new MissionFeedbackEvent(MissionCue.Impact, environment.NearestAlarmPosition(player.transform.position), default, 0.3f));
        }

        // 연출 전용 경량 난수를 사용해 Unity 전역 Random 상태와 결정성 계약을 보존합니다.
        private float NextUnit()
        {
            randomState = randomState * 1664525u + 1013904223u;
            return (randomState >> 8) / 16777216f;
        }
    }
}

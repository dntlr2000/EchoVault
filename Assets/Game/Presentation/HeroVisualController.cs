using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class HeroVisualController : MonoBehaviour
    {
        [SerializeField] private HeroAssetKind kind;
        [SerializeField] private Transform modelRoot;

        private readonly List<MaterialSlot> slots = new List<MaterialSlot>();
        private MaterialPropertyBlock properties;
        private RelayGimmick relay;
        private VaultDoor gate;
        private VaultCoreObjective core;
        private NoraDataCache cache;
        private SecurityTurret turret;
        private DamageReceiver health;
        private ScanTarget scan;
        private Color previousSignal;
        private bool previousHighlight;
        private bool visualDirty = true;

        private sealed class MaterialSlot
        {
            public Renderer Renderer;
            public int Index;
            public Color BaseColor;
            public Color Emission;
            public bool IsSignal;
        }

        public HeroAssetKind Kind { get { return kind; } }
        public Transform ModelRoot { get { return modelRoot; } }
        public Color SignalColor { get; private set; }

        // 역할, 모델 계층과 원본 PBR 재질 값을 저장하며 공유 재질 자산은 수정하지 않습니다.
        public void Configure(HeroAssetKind assetKind, Transform visualRoot)
        {
            kind = assetKind;
            modelRoot = visualRoot;
            if (properties == null)
                properties = new MaterialPropertyBlock();
            slots.Clear();
            foreach (Renderer renderer in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    Material material = materials[index];
                    if (material == null)
                        throw new InvalidOperationException("M4 renderer has a missing material: " + renderer.name);
                    slots.Add(new MaterialSlot
                    {
                        Renderer = renderer,
                        Index = index,
                        BaseColor = material.GetColor("_BaseColor"),
                        Emission = material.GetColor("_EmissionColor"),
                        IsSignal = material.name.StartsWith("M4_Emit_", StringComparison.Ordinal)
                    });
                }
            }
            visualDirty = true;
        }

        // Binder가 게임 컴포넌트를 모두 추가한 뒤 상태 소유자를 캐시합니다.
        private void Start()
        {
            relay = GetComponent<RelayGimmick>();
            gate = GetComponent<VaultDoor>();
            core = GetComponent<VaultCoreObjective>();
            cache = GetComponent<NoraDataCache>();
            turret = GetComponent<SecurityTurret>();
            health = GetComponent<DamageReceiver>();
            scan = GetComponent<ScanTarget>();
            if (slots.Count == 0 && modelRoot != null)
                Configure(kind, modelRoot);
        }

        // 게임 상태와 스캔을 읽어서 변경된 때에만 인스턴스별 발광·표면색을 적용합니다.
        private void LateUpdate()
        {
            Color signal = EvaluateSignalColor();
            bool highlighted = scan != null && scan.IsRevealed;
            if (!visualDirty && signal == previousSignal && highlighted == previousHighlight)
                return;
            SignalColor = signal;
            foreach (MaterialSlot slot in slots)
            {
                if (slot.Renderer == null)
                    continue;
                Color color = slot.IsSignal ? signal : slot.BaseColor;
                Color emission = slot.IsSignal ? signal * 2.2f : slot.Emission;
                if (highlighted)
                {
                    color = Color.Lerp(color, new Color(0.12f, 0.95f, 1f), 0.55f);
                    emission = Color.Lerp(emission, new Color(0.1f, 1.9f, 2.2f), 0.65f);
                }
                properties.Clear();
                properties.SetColor("_BaseColor", color);
                properties.SetColor("_EmissionColor", emission);
                slot.Renderer.SetPropertyBlock(properties, slot.Index);
            }
            previousSignal = signal;
            previousHighlight = highlighted;
            visualDirty = false;
        }

        // 진행 권한을 건드리지 않고 역할별 신호색만 현재 게임 상태에서 도출합니다.
        private Color EvaluateSignalColor()
        {
            switch (kind)
            {
                case HeroAssetKind.EchoCore:
                    if (core != null && core.IsAcquired)
                        return new Color(0.035f, 0.09f, 0.12f);
                    return MissionDirector.Instance != null && MissionDirector.Instance.Phase == MissionPhase.VaultUnlocked
                        ? new Color(0.05f, 0.9f, 1f) : new Color(0.45f, 0.15f, 0.9f);
                case HeroAssetKind.PowerRelay:
                    return relay != null && relay.IsActivated
                        ? new Color(0.1f, 1f, 0.35f) : new Color(1f, 0.45f, 0.04f);
                case HeroAssetKind.EmergencyGate:
                    return gate != null && gate.IsFullyOpen
                        ? new Color(0.15f, 1f, 0.4f) : new Color(1f, 0.45f, 0.04f);
                case HeroAssetKind.SecurityTurret:
                    return turret != null && turret.IsStunned
                        ? new Color(0.08f, 0.75f, 1f) : new Color(1f, 0.065f, 0.09f);
                case HeroAssetKind.DataCache:
                    return cache != null && cache.IsRecovered
                        ? new Color(0.12f, 0.42f, 0.35f) : new Color(0.6f, 0.18f, 1f);
                case HeroAssetKind.PowerCell:
                    return health != null && health.NormalizedHealth < 0.6f
                        ? new Color(1f, 0.12f, 0.025f) : new Color(1f, 0.45f, 0.02f);
                default:
                    return health != null && health.NormalizedHealth < 0.35f
                        ? new Color(1f, 0.09f, 0.06f) : new Color(0.05f, 0.8f, 1f);
            }
        }

        // FBX가 중복 이름에 붙인 접미사는 모델 내부에서만 허용하며 의미 피벗을 정확히 하나 찾습니다.
        public Transform RequirePart(string semanticName)
        {
            Transform match = null;
            foreach (Transform candidate in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!string.Equals(candidate.name, semanticName, StringComparison.Ordinal) &&
                    !candidate.name.StartsWith(semanticName + ".", StringComparison.Ordinal))
                    continue;
                if (match != null)
                    throw new InvalidOperationException("M4 semantic pivot is ambiguous: " + semanticName);
                match = candidate;
            }
            if (match == null)
                throw new InvalidOperationException("M4 semantic pivot is missing: " + semanticName);
            return match;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class ScanTarget : MonoBehaviour
    {
        [SerializeField] private Color highlightColor = new Color(0.1f, 0.95f, 1f);
        [SerializeField] private Renderer[] targetRenderers;

        private readonly List<Material> materials = new List<Material>();
        private readonly List<Color> originalColors = new List<Color>();
        private readonly List<Color> originalEmissions = new List<Color>();
        private Coroutine revealRoutine;

        public bool IsRevealed { get; private set; }
        public int RevealCount { get; private set; }

        // 하위 Renderer의 인스턴스 재질과 원래 색상을 저장합니다.
        private void Awake()
        {
            CacheMaterials();
        }

        // 기존 강조를 갱신하고 지정 시간 동안 대상을 밝게 표시합니다.
        public void Reveal(float duration)
        {
            if (materials.Count == 0)
                CacheMaterials();
            if (revealRoutine != null)
                StopCoroutine(revealRoutine);
            RevealCount++;
            revealRoutine = StartCoroutine(RevealRoutine(Mathf.Max(0.1f, duration)));
        }

        // 강조 색상을 적용한 뒤 시간이 지나면 원래 색상으로 복구합니다.
        private IEnumerator RevealRoutine(float duration)
        {
            SetHighlighted(true);
            yield return new WaitForSeconds(duration);
            SetHighlighted(false);
            revealRoutine = null;
        }

        // Renderer 재질을 수집하고 각 기본 색상을 기록합니다.
        private void CacheMaterials()
        {
            materials.Clear();
            originalColors.Clear();
            originalEmissions.Clear();
            if (GetComponent<HeroVisualController>() != null)
                return; // M4는 역할 상태와 강조를 HeroVisualController의 PropertyBlock에서 합성합니다.
            if (targetRenderers == null || targetRenderers.Length == 0)
                targetRenderers = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer renderer = targetRenderers[i];
                if (renderer == null || !renderer.enabled || renderer is LineRenderer)
                    continue;
                Material material = renderer.material;
                materials.Add(material);
                originalColors.Add(ReadColor(material));
                originalEmissions.Add(material.HasProperty("_EmissionColor")
                    ? material.GetColor("_EmissionColor") : Color.black);
            }
        }

        // 저장된 모든 재질에 강조색 또는 원래 색상을 적용합니다.
        private void SetHighlighted(bool highlighted)
        {
            IsRevealed = highlighted;
            for (int i = 0; i < materials.Count && i < originalColors.Count; i++)
            {
                Material material = materials[i];
                if (material == null)
                    continue;
                Color color = highlighted
                    ? Color.Lerp(originalColors[i], highlightColor, 0.75f)
                    : originalColors[i];
                WriteColor(material, color);
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", highlighted ? highlightColor * 2f : originalEmissions[i]);
            }
        }

        // URP 또는 기본 셰이더에서 현재 주 색상을 읽습니다.
        private static Color ReadColor(Material material)
        {
            if (material != null && material.HasProperty("_BaseColor"))
                return material.GetColor("_BaseColor");
            return material != null ? material.color : Color.white;
        }

        // URP와 기본 셰이더의 주 색상 속성을 함께 갱신합니다.
        private static void WriteColor(Material material, Color color)
        {
            if (material == null)
                return;
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
        }

        // 비활성화되는 대상의 강조를 해제합니다.
        private void OnDisable()
        {
            if (revealRoutine != null)
                StopCoroutine(revealRoutine);
            revealRoutine = null;
            SetHighlighted(false);
        }
    }
}

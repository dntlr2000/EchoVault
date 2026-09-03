using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    public static class HeroAssetLibrary
    {
        public const string ResourceRoot = "HeroAssets/M4/";

        // Blender 원본에서 파생된 소비자 전용 Prefab Variant를 명시적 이름으로 찾습니다.
        public static GameObject LoadPrefab(HeroAssetKind kind)
        {
            GameObject prefab = Resources.Load<GameObject>(ResourceRoot + "M4_" + kind);
            if (prefab == null)
                throw new InvalidOperationException("M4 hero Prefab is missing: " + kind);
            return prefab;
        }

        // Stable spawn 루트와 식별자는 보존하고 회색 상자 렌더러를 소비자 M4 시각으로 교체합니다.
        public static HeroVisualController Attach(GameObject owner, HeroAssetKind kind)
        {
            HeroVisualController existing = owner.GetComponent<HeroVisualController>();
            if (existing != null && existing.ModelRoot != null)
            {
                if (existing.Kind != kind)
                    throw new InvalidOperationException("M4 visual role disagrees with its stable owner.");
                return existing;
            }

            GameObject prefab = LoadPrefab(kind);
            Renderer[] legacyRenderers = owner.GetComponentsInChildren<Renderer>(true);
            Collider[] legacyColliders = owner.GetComponentsInChildren<Collider>(true);
            Transform parent = owner.transform;
            if (kind == HeroAssetKind.PlayerDrone)
            {
                parent = owner.transform.Find("Visual");
                if (parent == null)
                    throw new InvalidOperationException("M4 drone requires the existing hover Visual pivot.");
            }

            GameObject model = UnityEngine.Object.Instantiate(prefab, parent, false);
            model.name = "M4_" + kind;
            foreach (Renderer renderer in legacyRenderers)
                if (renderer != null && !(renderer is LineRenderer))
                    renderer.enabled = false;
            if (kind != HeroAssetKind.PlayerDrone)
            {
                foreach (Collider collider in legacyColliders)
                    if (collider != null)
                        collider.enabled = false;
                CreateGameplayCollider(owner, kind);
            }

            HeroVisualController controller = existing != null ? existing : owner.AddComponent<HeroVisualController>();
            controller.Configure(kind, model.transform);
            return controller;
        }

        // 새 모델의 미터 크기에 맞는 충돌체를 시각 계층과 독립된 자식에 구성합니다.
        private static void CreateGameplayCollider(GameObject owner, HeroAssetKind kind)
        {
            if (kind == HeroAssetKind.EmergencyGate)
                return; // 고정 문틀과 이동 Panel의 Collider는 전용 Variant가 소유합니다.

            Vector3 size;
            Vector3 center;
            switch (kind)
            {
                case HeroAssetKind.EchoCore:
                    size = new Vector3(1.6f, 1.9f, 1.6f);
                    center = new Vector3(0f, 0.95f, 0f);
                    break;
                case HeroAssetKind.PowerRelay:
                    size = new Vector3(1.24f, 2.16f, 1.04f);
                    center = new Vector3(0f, 1.08f, 0f);
                    break;
                case HeroAssetKind.SecurityTurret:
                    size = new Vector3(1.26f, 1.55f, 1.26f);
                    center = new Vector3(0f, 0.775f, 0f);
                    break;
                case HeroAssetKind.DataCache:
                    size = new Vector3(1.14f, 0.61f, 0.88f);
                    center = new Vector3(0f, 0.305f, 0f);
                    break;
                case HeroAssetKind.PowerCell:
                    size = new Vector3(0.8f, 1.47f, 0.8f);
                    center = new Vector3(0f, 0.735f, 0f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }

            var collisionRoot = new GameObject("M4_GameplayCollider");
            collisionRoot.transform.SetParent(owner.transform, false);
            BoxCollider body = collisionRoot.AddComponent<BoxCollider>();
            body.size = size;
            body.center = center;
        }
    }
}

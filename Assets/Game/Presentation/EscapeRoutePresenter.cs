using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class EscapeRoutePresenter : MonoBehaviour
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private Mesh mesh;
        private Material occludedMaterial;
        private MeshRenderer visibleRenderer, occludedRenderer;
        private MissionEscapeController escape;
        private int revision = -1;
        public int RenderedSegmentCount => mesh != null ? mesh.vertexCount / 4 : 0;
        public bool IsVisible => visibleRenderer != null && visibleRenderer.enabled && RenderedSegmentCount > 0;

        // 빌드에 포함된 경로 재질로 정상·가림 표시를 각각 한 Renderer에 설치합니다.
        private void Start()
        {
            Material material = Resources.Load<Material>("Presentation/M9/M9_EscapeRoute");
            if (material == null || material.shader == null) throw new InvalidOperationException("M9 escape route material is missing.");
            mesh = new Mesh { name = "M9_RuntimeEscapeRoute" };
            mesh.MarkDynamic();
            visibleRenderer = CreateRenderer("M9_Route_Visible", material);
            occludedMaterial = new Material(material) { name = "M9_Route_Occluded" };
            occludedMaterial.SetInt("_ZTest", (int)CompareFunction.Greater);
            occludedMaterial.SetFloat("_WidthScale", 0.5f);
            occludedMaterial.SetColor("_Color", new Color(0.2f, 0.95f, 1f, 0.22f));
            occludedRenderer = CreateRenderer("M9_Route_Occluded", occludedMaterial);
        }

        // Stage 좌표가 이미 월드 좌표이므로 Mesh 루트의 변환을 항등으로 유지합니다.
        private MeshRenderer CreateRenderer(string objectName, Material material)
        {
            var root = new GameObject(objectName);
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = Vector3.one;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        // 경로가 바뀔 때만 Mesh를 재작성하고 탈출 밖에서는 두 표시를 함께 숨깁니다.
        private void LateUpdate()
        {
            if (visibleRenderer == null) return;
            if (escape == null) escape = MissionDirector.Instance != null ? MissionDirector.Instance.Escape : null;
            bool show = escape != null && escape.IsActive && escape.HasValidRoute && !GameSessionController.IsSimulationSuspended;
            visibleRenderer.enabled = occludedRenderer.enabled = show;
            if (!show || revision == escape.RouteRevision) return;
            revision = escape.RouteRevision;
            Rebuild(escape.RouteWorldPoints);
        }

        // 통로 셀 사이에만 화살표 UV를 가진 얇은 띠를 만들어 코너를 대각선으로 자르지 않습니다.
        private void Rebuild(IReadOnlyList<Vector3> points)
        {
            vertices.Clear(); uvs.Clear(); triangles.Clear();
            float distance = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 delta = points[i] - points[i - 1];
                float length = delta.magnitude;
                if (length <= 0.001f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, delta.normalized) * 0.22f;
                int start = vertices.Count;
                vertices.Add(points[i - 1] - side); vertices.Add(points[i - 1] + side);
                vertices.Add(points[i] + side); vertices.Add(points[i] - side);
                uvs.Add(new Vector2(distance, -1f)); uvs.Add(new Vector2(distance, 1f));
                uvs.Add(new Vector2(distance + length, 1f)); uvs.Add(new Vector2(distance + length, -1f));
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
                distance += length;
            }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        // 런타임 Mesh와 복제 재질만 해제하고 공유 Resources 재질은 보존합니다.
        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (occludedMaterial != null) Destroy(occludedMaterial);
        }
    }
}

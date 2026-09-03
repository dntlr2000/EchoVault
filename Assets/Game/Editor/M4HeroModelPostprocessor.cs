using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public sealed class M4HeroModelPostprocessor : AssetPostprocessor
    {
        // M4 정적 FBX에 한해 원본 월드 형상을 유지하면서 모든 피벗을 Unity 축·단위 배율로 정규화합니다.
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Game/Art/M4/Models/", StringComparison.Ordinal) ||
                !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                return;
            if (root.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                throw new InvalidOperationException("M4 axis normalization supports static rigid-part assets only.");

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            var originalMatrices = new Dictionary<Transform, Matrix4x4>();
            foreach (Transform part in transforms)
                originalMatrices.Add(part, part.localToWorldMatrix);
            var processedMeshes = new HashSet<Mesh>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (!processedMeshes.Add(mesh))
                    throw new InvalidOperationException("M4 source must use independent rigid-part mesh data.");
                BakeOrientation(mesh, originalMatrices[filter.transform]);
            }
            // 부모를 먼저 정규화한 뒤 저장한 월드 위치를 복원해 Head/CoreRotor/Panel 계층을 보존합니다.
            foreach (Transform part in transforms)
            {
                part.position = originalMatrices[part].GetColumn(3);
                part.rotation = Quaternion.identity;
                part.localScale = Vector3.one;
            }
        }

        // 메시 위치는 피벗에 남기고 방향·배율만 정점/법선/접선에 적용합니다.
        private static void BakeOrientation(Mesh mesh, Matrix4x4 matrix)
        {
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            for (int index = 0; index < vertices.Length; index++)
                vertices[index] = matrix.MultiplyVector(vertices[index]);
            for (int index = 0; index < normals.Length; index++)
                normals[index] = normalMatrix.MultiplyVector(normals[index]).normalized;
            for (int index = 0; index < tangents.Length; index++)
            {
                Vector3 direction = matrix.MultiplyVector(tangents[index]).normalized;
                tangents[index] = new Vector4(direction.x, direction.y, direction.z,
                    tangents[index].w * (matrix.determinant < 0f ? -1f : 1f));
            }
            mesh.vertices = vertices;
            if (normals.Length > 0) mesh.normals = normals;
            if (tangents.Length > 0) mesh.tangents = tangents;
            if (matrix.determinant < 0f)
            {
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    int[] indices = mesh.GetTriangles(submesh);
                    for (int index = 0; index < indices.Length; index += 3)
                    {
                        int swap = indices[index + 1];
                        indices[index + 1] = indices[index + 2];
                        indices[index + 2] = swap;
                    }
                    mesh.SetTriangles(indices, submesh);
                }
            }
            mesh.RecalculateBounds();
        }

        // 정규화 계약 변경 시 Unity가 M4 모델을 다시 가져오게 합니다.
        public override uint GetVersion()
        {
            return 1;
        }
    }
}

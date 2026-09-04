using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public sealed class M8EnvironmentModelPostprocessor : AssetPostprocessor
    {
        // M8 정적 FBX의 월드 형상을 보존하면서 Blender 축 보정을 메시 데이터에 굽고 루트를 항등 Transform으로 만듭니다.
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Game/Art/M8/Models/", StringComparison.Ordinal) ||
                !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                return;
            if (root.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                throw new InvalidOperationException("M8 environment axis normalization supports static meshes only.");

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            var originalMatrices = new Dictionary<Transform, Matrix4x4>();
            for (int index = 0; index < transforms.Length; index++)
                originalMatrices.Add(transforms[index], transforms[index].localToWorldMatrix);
            var processedMeshes = new HashSet<Mesh>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (!processedMeshes.Add(mesh))
                    throw new InvalidOperationException("M8 source must use independent static mesh data.");
                BakeOrientation(mesh, originalMatrices[filter.transform]);
            }

            for (int index = 0; index < transforms.Length; index++)
            {
                Transform part = transforms[index];
                part.position = originalMatrices[part].GetColumn(3);
                part.rotation = Quaternion.identity;
                part.localScale = Vector3.one;
            }
        }

        // 메시 피벗 위치는 유지하고 회전·배율만 정점, 법선과 접선에 적용합니다.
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
                tangents[index] = new Vector4(
                    direction.x,
                    direction.y,
                    direction.z,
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

        // 정규화 계약 변경 시 Unity가 M8 FBX를 다시 가져오도록 import 버전을 제공합니다.
        public override uint GetVersion()
        {
            return 1;
        }
    }
}

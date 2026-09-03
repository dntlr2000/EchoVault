using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class HeroAssetEditModeTests
    {
        // 여섯 세트의 일곱 모델이 1m 단위 Model Prefab Variant와 완전한 URP 재질로 전달됐는지 검사합니다.
        [TestCase(HeroAssetKind.EchoCore)]
        [TestCase(HeroAssetKind.PlayerDrone)]
        [TestCase(HeroAssetKind.PowerRelay)]
        [TestCase(HeroAssetKind.SecurityTurret)]
        [TestCase(HeroAssetKind.EmergencyGate)]
        [TestCase(HeroAssetKind.DataCache)]
        [TestCase(HeroAssetKind.PowerCell)]
        public void HeroModel_HasPortableScaleMaterialsAndPrefabVariant(HeroAssetKind kind)
        {
            GameObject prefab = HeroAssetLibrary.LoadPrefab(kind);
            Assert.That(PrefabUtility.GetPrefabAssetType(prefab), Is.EqualTo(PrefabAssetType.Variant));
            string modelPath = "Assets/Game/Art/M4/Models/" + kind + ".fbx";
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.globalScale, Is.EqualTo(1f));
            Assert.That(importer.bakeAxisConversion, Is.True);
            Assert.That(importer.importAnimation, Is.False);
            Assert.That(importer.isReadable, Is.False);
            Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(Quaternion.Angle(prefab.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f));

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                Assert.That(renderers.Length, Is.GreaterThan(5));
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        Assert.That(material, Is.Not.Null, renderer.name);
                        Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                        Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith("Assets/Game/Art/M4/Materials/"));
                        Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.True);
                    }
                }
                Vector3[] expectedSizes =
                {
                    new Vector3(1.6f, 1.9f, 1.6f), new Vector3(2.11f, 0.56f, 1.54f),
                    new Vector3(1.24f, 2.16f, 1.04f), new Vector3(1.26f, 1.55f, 1.6f),
                    new Vector3(3f, 3.22f, 0.88f), new Vector3(1.14f, 0.61f, 0.88f),
                    new Vector3(0.8f, 1.47f, 0.8f)
                };
                Vector3 expected = expectedSizes[(int)kind];
                for (int axis = 0; axis < 3; axis++)
                    Assert.That(bounds.size[axis], Is.EqualTo(expected[axis]).Within(0.2f), kind + " axis " + axis);
                Assert.That(instance.GetComponentsInChildren<MeshFilter>().All(filter => filter.sharedMesh != null), Is.True);
                Assert.That(instance.GetComponentsInChildren<MonoBehaviour>(true).Any(component => component == null), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        // 전방 총구·회전체·문 패널의 피벗과 차단체가 원점 루트와 분리돼 있는지 검사합니다.
        [Test]
        public void HeroPivots_UseUnityUpAndForwardWithIndependentDoorCollider()
        {
            GameObject drone = HeroAssetLibrary.LoadPrefab(HeroAssetKind.PlayerDrone);
            Transform muzzle = FindPart(drone, "Muzzle");
            Vector3 muzzlePosition = drone.transform.InverseTransformPoint(muzzle.position);
            Assert.That(muzzlePosition.z, Is.EqualTo(0.95f).Within(0.01f));
            Assert.That(muzzlePosition.y, Is.EqualTo(0.09f).Within(0.01f));

            GameObject core = HeroAssetLibrary.LoadPrefab(HeroAssetKind.EchoCore);
            Assert.That(core.transform.InverseTransformPoint(FindPart(core, "CoreRotor").position).y,
                Is.EqualTo(1.18f).Within(0.01f));
            GameObject turret = HeroAssetLibrary.LoadPrefab(HeroAssetKind.SecurityTurret);
            Assert.That(turret.transform.InverseTransformPoint(FindPart(turret, "Head").position).y,
                Is.EqualTo(1.23f).Within(0.01f));

            GameObject gate = HeroAssetLibrary.LoadPrefab(HeroAssetKind.EmergencyGate);
            Transform panel = FindPart(gate, "Panel");
            BoxCollider blocker = panel.GetComponent<BoxCollider>();
            Assert.That(panel, Is.Not.SameAs(gate.transform));
            Assert.That(blocker, Is.Not.Null);
            Assert.That(blocker.isTrigger, Is.False);
            Assert.That(blocker.enabled, Is.True);
            Assert.That(blocker.size, Is.EqualTo(new Vector3(2.46f, 2.6f, 0.32f)));
            Assert.That(gate.GetComponentsInChildren<Collider>().Length, Is.EqualTo(3));
            Transform shutter = FindPart(gate, "ShutterVisual");
            Assert.That(shutter.parent, Is.SameAs(panel));
            Assert.That(shutter.GetComponentsInChildren<Collider>(true), Is.Empty);
            Transform[] headers = gate.GetComponentsInChildren<Transform>()
                .Where(part => part.name == "Signal_Header" || part.name.StartsWith("Signal_Header.")).ToArray();
            Assert.That(headers.Length, Is.EqualTo(2));
            Assert.That(headers.Any(part => gate.transform.InverseTransformPoint(part.position).z > 0.4f), Is.True);
            Assert.That(headers.Any(part => gate.transform.InverseTransformPoint(part.position).z < -0.4f), Is.True);
        }

        // FBX 내부의 의미 이름 또는 Blender 숫자 접미사를 갖는 유일한 피벗을 찾습니다.
        private static Transform FindPart(GameObject prefab, string name)
        {
            return prefab.GetComponentsInChildren<Transform>(true).Single(part =>
                part.name == name || part.name.StartsWith(name + ".", StringComparison.Ordinal));
        }
    }
}

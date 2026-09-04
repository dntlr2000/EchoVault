using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M7NoraContextMigration
    {
        private const string ScenePath = "Assets/Game/Scenes/M2_EchoVault.unity";
        private const string ProfilePath = "Assets/Game/Content/Nora/NoraGameKnowledgeProfile.asset";

        // 메뉴와 batchmode에서 기존 Scene 구성을 보존한 채 M7 게임 지식 프로파일만 연결합니다.
        [MenuItem("Echo Vault/M7/Apply NORA Context Migration")]
        public static void ApplyToEchoVaultScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            NoraPresentationDriver presentation = UnityEngine.Object.FindAnyObjectByType<NoraPresentationDriver>();
            if (presentation == null)
                throw new InvalidOperationException("M2 Scene에서 NoraPresentationDriver를 찾지 못했습니다.");

            NoraGameKnowledgeProfile profile =
                AssetDatabase.LoadAssetAtPath<NoraGameKnowledgeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<NoraGameKnowledgeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            profile.ConfigurePrototypeV01();
            EditorUtility.SetDirty(profile);

            var serialized = new SerializedObject(presentation);
            SerializedProperty property = serialized.FindProperty("gameKnowledgeProfile");
            if (property == null)
                throw new InvalidOperationException("NORA gameKnowledgeProfile 직렬화 필드를 찾지 못했습니다.");
            property.objectReferenceValue = profile;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("M2 Scene에 NORA M7 구성을 저장하지 못했습니다.");
        }
    }
}

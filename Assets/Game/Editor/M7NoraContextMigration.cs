using System;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game.Editor
{
    public static class M7NoraContextMigration
    {
        private const string ScenePath = "Assets/Game/Scenes/M2_EchoVault.unity";
        private const string CharacterProfilePath =
            "Assets/Game/Content/Nora/NoraCharacterProfile.asset";
        private const string KnowledgeProfilePath =
            "Assets/Game/Content/Nora/NoraGameKnowledgeProfile.asset";

        // 기존 Scene을 보존하면서 공식 AI Character Kit V4의 canon, Lore와 Runtime Provider를 연결합니다.
        [MenuItem("Echo Vault/M7/Apply NORA V4 Grounding Migration")]
        public static void ApplyToEchoVaultScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            NoraPresentationDriver presentation = UnityEngine.Object.FindAnyObjectByType<NoraPresentationDriver>();
            if (presentation == null)
                throw new InvalidOperationException("M2 Scene에서 NoraPresentationDriver를 찾지 못했습니다.");

            CharacterProfile character =
                AssetDatabase.LoadAssetAtPath<CharacterProfile>(CharacterProfilePath);
            if (character == null)
                throw new InvalidOperationException("NORA CharacterProfile을 찾지 못했습니다.");
            M3NoraSceneFactory.ConfigureCharacterProfile(character);

            NoraGameKnowledgeProfile knowledge =
                AssetDatabase.LoadAssetAtPath<NoraGameKnowledgeProfile>(KnowledgeProfilePath);
            if (knowledge == null)
            {
                knowledge = ScriptableObject.CreateInstance<NoraGameKnowledgeProfile>();
                AssetDatabase.CreateAsset(knowledge, KnowledgeProfilePath);
            }
            knowledge.ConfigurePrototypeV01();
            EditorUtility.SetDirty(knowledge);

            NpcLoreProfile lore =
                AssetDatabase.LoadAssetAtPath<NpcLoreProfile>(M3NoraSceneFactory.LoreProfilePath);
            if (lore == null)
            {
                lore = ScriptableObject.CreateInstance<NpcLoreProfile>();
                AssetDatabase.CreateAsset(lore, M3NoraSceneFactory.LoreProfilePath);
            }
            M3NoraSceneFactory.ConfigureLoreProfile(lore);

            MissionDirector mission = UnityEngine.Object.FindAnyObjectByType<MissionDirector>();
            PlayerDroneController player = UnityEngine.Object.FindAnyObjectByType<PlayerDroneController>();
            DungeonStageBootstrap bootstrap = UnityEngine.Object.FindAnyObjectByType<DungeonStageBootstrap>();
            NpcConversationBehaviour conversation = presentation.GetComponent<NpcConversationBehaviour>();
            NpcActionCoordinator actionCoordinator = presentation.GetComponent<NpcActionCoordinator>();
            if (mission == null || player == null || bootstrap == null ||
                conversation == null || actionCoordinator == null)
            {
                throw new InvalidOperationException("NORA V4 연결에 필요한 Scene 참조가 없습니다.");
            }

            NoraRuntimeContextProvider provider =
                presentation.GetComponent<NoraRuntimeContextProvider>();
            if (provider == null)
                provider = presentation.gameObject.AddComponent<NoraRuntimeContextProvider>();
            provider.Configure(mission, player, bootstrap);
            EditorUtility.SetDirty(provider);

            NpcContextCoordinator contextCoordinator =
                presentation.GetComponent<NpcContextCoordinator>();
            if (contextCoordinator == null)
                contextCoordinator = presentation.gameObject.AddComponent<NpcContextCoordinator>();
            M3NoraSceneFactory.ConfigureContextCoordinator(contextCoordinator, lore, provider);
            EditorUtility.SetDirty(contextCoordinator);

            SerializedObject conversationSerialized = new SerializedObject(conversation);
            conversationSerialized.FindProperty("characterProfile").objectReferenceValue = character;
            conversationSerialized.FindProperty("presentationDriverSource").objectReferenceValue = presentation;
            conversationSerialized.FindProperty("conversationMode").enumValueIndex =
                (int)NpcConversationMode.BackendContext;
            conversationSerialized.FindProperty("contextCoordinator").objectReferenceValue = contextCoordinator;
            conversationSerialized.FindProperty("actionCoordinator").objectReferenceValue = actionCoordinator;
            conversationSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(conversation);

            var serialized = new SerializedObject(presentation);
            serialized.FindProperty("gameKnowledgeProfile").objectReferenceValue = knowledge;
            serialized.FindProperty("runtimeContextProvider").objectReferenceValue = provider;
            serialized.FindProperty("conversationMode").enumValueIndex =
                (int)NpcConversationMode.BackendContext;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("M2 Scene에 NORA M7 구성을 저장하지 못했습니다.");
        }
    }
}

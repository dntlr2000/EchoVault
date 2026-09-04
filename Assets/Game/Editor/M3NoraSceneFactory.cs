using System;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public static class M3NoraSceneFactory
    {
        private const string ContentFolder = "Assets/Game/Content";
        private const string NoraContentFolder = "Assets/Game/Content/Nora";
        private const string CharacterProfilePath = NoraContentFolder + "/NoraCharacterProfile.asset";
        private const string ActionProfilePath = NoraContentFolder + "/NoraActionProfile.asset";
        private const string ContextProfilePath = NoraContentFolder + "/NoraMissionContextProfile.asset";
        private const string GameKnowledgeProfilePath = NoraContentFolder + "/NoraGameKnowledgeProfile.asset";

        // M2 대표 장면에 NORA 오프라인 Mock, 표시 드라이버와 제한 행동 3종을 연결합니다.
        public static NoraPresentationDriver Create(
            MissionDirector mission,
            PlayerDroneController player,
            DungeonStageBootstrap bootstrap)
        {
            NoraAssets assets = EnsureAssets();
            GameObject root = new GameObject("M3_NORA_OfflineSafe");
            NoraPresentationDriver presentation = root.AddComponent<NoraPresentationDriver>();
            NoraRevealNearestRelayHandler reveal = root.AddComponent<NoraRevealNearestRelayHandler>();
            NoraOpenEmergencyGateHandler gate = root.AddComponent<NoraOpenEmergencyGateHandler>();
            NoraEmergencyRepairHandler repair = root.AddComponent<NoraEmergencyRepairHandler>();
            NpcActionCoordinator coordinator = root.AddComponent<NpcActionCoordinator>();
            NpcConversationBehaviour conversation = root.AddComponent<NpcConversationBehaviour>();

            reveal.Configure(mission, bootstrap, player);
            gate.Configure(mission, bootstrap, player);
            repair.Configure(mission, bootstrap, player);
            ConfigureCoordinator(coordinator, assets.ActionProfile, reveal, gate, repair);
            ConfigureConversation(conversation, assets.CharacterProfile, presentation, coordinator);
            presentation.Configure(
                assets.ContextProfile,
                assets.GameKnowledgeProfile,
                mission,
                player,
                conversation,
                coordinator,
                NpcConversationMode.Mock);
            return presentation;
        }

        // NORA Character, Action과 단계별 안내 프로파일을 생성하거나 v0.1 내용으로 갱신합니다.
        private static NoraAssets EnsureAssets()
        {
            EnsureFolder("Assets/Game", ContentFolder);
            EnsureFolder(ContentFolder, NoraContentFolder);

            CharacterProfile character = EnsureAsset<CharacterProfile>(CharacterProfilePath);
            NpcActionProfile action = EnsureAsset<NpcActionProfile>(ActionProfilePath);
            NoraMissionContextProfile context = EnsureAsset<NoraMissionContextProfile>(ContextProfilePath);
            NoraGameKnowledgeProfile knowledge = EnsureAsset<NoraGameKnowledgeProfile>(GameKnowledgeProfilePath);
            ConfigureCharacterProfile(character);
            ConfigureActionProfile(action);
            ConfigureContextProfile(context);
            ConfigureGameKnowledgeProfile(knowledge);
            AssetDatabase.SaveAssets();
            return new NoraAssets(character, action, context, knowledge);
        }

        // Character Profile에 NORA의 고정 신원, 말투와 오프라인 기본 응답을 기록합니다.
        private static void ConfigureCharacterProfile(CharacterProfile profile)
        {
            SerializedObject serialized = new SerializedObject(profile);
            serialized.FindProperty("characterId").stringValue = "nora-echo-vault-offline-v1";
            serialized.FindProperty("displayName").stringValue = "NORA";
            serialized.FindProperty("personality").stringValue =
                "폐쇄된 ECHO VAULT의 생존 오퍼레이터. 침착하고 절제되며 플레이어 안전과 임무 연속성을 우선한다.";
            serialized.FindProperty("speechStyle").stringValue =
                "짧고 명확한 한국어 문장. 확인된 사실과 현재 가능한 행동만 말하고 권한을 과장하지 않는다.";
            serialized.FindProperty("exampleDialogue").stringValue =
                "두 전력 중계기를 복구한 뒤 에코 코어를 회수하세요. T 통신창에서 자유롭게 묻거나 빠른 명령을 사용할 수 있습니다.";
            serialized.FindProperty("defaultEmotion").enumValueIndex = (int)NpcEmotion.Neutral;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        // 정확 일치 Mock 문구를 세 Action ID와 우선순위가 고정된 바인딩으로 기록합니다.
        private static void ConfigureActionProfile(NpcActionProfile profile)
        {
            SerializedObject serialized = new SerializedObject(profile);
            SerializedProperty bindings = serialized.FindProperty("bindings");
            bindings.arraySize = 3;
            WriteBinding(
                bindings.GetArrayElementAtIndex(0),
                "request_reveal_nearest_relay",
                "사용자가 중계기나 다음 목표의 위치 표시를 요청하면 선택한다. 현재 단계·거리·남은 횟수는 추론하거나 거부하지 말고 게임 클라이언트의 CanExecute 검증에 맡긴다.",
                NoraActionIds.RevealNearestRelayText,
                NoraActionIds.RevealNearestRelay,
                100);
            WriteBinding(
                bindings.GetArrayElementAtIndex(1),
                "request_open_emergency_gate",
                "사용자가 비상문 개방이나 우회를 요청하면 선택한다. 현재 단계·거리·문 상태·남은 횟수는 추론하거나 거부하지 말고 게임 클라이언트의 CanExecute 검증에 맡긴다.",
                NoraActionIds.OpenEmergencyGateText,
                NoraActionIds.OpenEmergencyGate,
                300);
            WriteBinding(
                bindings.GetArrayElementAtIndex(2),
                "request_emergency_repair",
                "사용자가 드론 긴급 수리나 체력 회복을 요청하면 선택한다. 생존·손상·진행 단계·남은 횟수는 추론하거나 거부하지 말고 게임 클라이언트의 CanExecute 검증에 맡긴다.",
                NoraActionIds.EmergencyRepairText,
                NoraActionIds.EmergencyRepair,
                200);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        // 단일 NpcActionBinding의 직렬화 필드를 결정적인 값으로 채웁니다.
        private static void WriteBinding(
            SerializedProperty binding,
            string triggerId,
            string condition,
            string exampleText,
            string actionId,
            int priority)
        {
            binding.FindPropertyRelative("triggerId").stringValue = triggerId;
            binding.FindPropertyRelative("conditionDescription").stringValue = condition;
            binding.FindPropertyRelative("exampleUserText").stringValue = exampleText;
            binding.FindPropertyRelative("actionId").stringValue = actionId;
            binding.FindPropertyRelative("priority").intValue = priority;
        }

        // 브리핑부터 완료까지 핵심 진행을 보장하는 오프라인 안내문을 기록합니다.
        private static void ConfigureContextProfile(NoraMissionContextProfile profile)
        {
            profile.Configure(
                "침투 경로가 열렸습니다. 두 전력 중계기를 복구하세요.",
                "중계기 신호를 추적 중입니다. 필요하면 '목표 위치 표시'를 요청하세요.",
                "두 중계기가 동기화됐습니다. 중앙 금고에서 에코 코어를 회수하세요.",
                "코어 연결을 확인했습니다. 보안 경보 전환에 대비하세요.",
                "보안 경보가 활성화됐습니다. 입구 추출 구역으로 복귀하세요. 가까운 비상문은 1회 우회할 수 있습니다.",
                "코어 전송은 NORA 해방, 코어 폐기는 위험 차단입니다. 최종 결정을 선택하세요.",
                "임무 종료를 확인했습니다.");
            EditorUtility.SetDirty(profile);
        }

        // NORA가 Backend와 오프라인 응답에 공통으로 사용할 프로토타입 게임 규칙을 기록합니다.
        private static void ConfigureGameKnowledgeProfile(NoraGameKnowledgeProfile profile)
        {
            profile.ConfigurePrototypeV01();
            EditorUtility.SetDirty(profile);
        }

        // Coordinator에 프로파일과 명시적인 소비자 Handler 3종만 등록합니다.
        private static void ConfigureCoordinator(
            NpcActionCoordinator coordinator,
            NpcActionProfile profile,
            params MonoBehaviour[] handlers)
        {
            SerializedObject serialized = new SerializedObject(coordinator);
            serialized.FindProperty("actionProfile").objectReferenceValue = profile;
            SerializedProperty sources = serialized.FindProperty("actionHandlerSources");
            sources.arraySize = handlers.Length;
            for (int i = 0; i < handlers.Length; i++)
                sources.GetArrayElementAtIndex(i).objectReferenceValue = handlers[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Conversation을 네트워크 주소를 사용하지 않는 Mock 모드와 NORA 표시·행동 구성에 고정합니다.
        private static void ConfigureConversation(
            NpcConversationBehaviour conversation,
            CharacterProfile character,
            NoraPresentationDriver presentation,
            NpcActionCoordinator coordinator)
        {
            SerializedObject serialized = new SerializedObject(conversation);
            serialized.FindProperty("characterProfile").objectReferenceValue = character;
            serialized.FindProperty("presentationDriverSource").objectReferenceValue = presentation;
            serialized.FindProperty("conversationMode").enumValueIndex = (int)NpcConversationMode.Mock;
            serialized.FindProperty("actionCoordinator").objectReferenceValue = coordinator;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // 지정 경로의 ScriptableObject를 재사용하고 없으면 새 에셋을 생성합니다.
        private static T EnsureAsset<T>(string assetPath) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        // 하위 Unity 에셋 폴더가 없을 때만 부모 아래에 생성합니다.
        private static void EnsureFolder(string parentPath, string childPath)
        {
            if (AssetDatabase.IsValidFolder(childPath))
                return;

            string childName = childPath.Substring(childPath.LastIndexOf('/') + 1);
            string guid = AssetDatabase.CreateFolder(parentPath, childName);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("NORA 콘텐츠 폴더를 만들지 못했습니다: " + childPath);
        }

        private sealed class NoraAssets
        {
            public CharacterProfile CharacterProfile { get; }
            public NpcActionProfile ActionProfile { get; }
            public NoraMissionContextProfile ContextProfile { get; }
            public NoraGameKnowledgeProfile GameKnowledgeProfile { get; }

            // 한 번 구성된 NORA 에셋 참조 세트를 Scene 생성 단계에 전달합니다.
            public NoraAssets(
                CharacterProfile characterProfile,
                NpcActionProfile actionProfile,
                NoraMissionContextProfile contextProfile,
                NoraGameKnowledgeProfile gameKnowledgeProfile)
            {
                CharacterProfile = characterProfile;
                ActionProfile = actionProfile;
                ContextProfile = contextProfile;
                GameKnowledgeProfile = gameKnowledgeProfile;
            }
        }
    }
}

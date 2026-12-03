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
        internal const string LoreProfilePath = NoraContentFolder + "/NoraLoreProfile.asset";

        // M2 대표 장면에 NORA V4 grounding, 표시 드라이버와 제한 행동 3종을 연결합니다.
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
            NoraRuntimeContextProvider contextProvider = root.AddComponent<NoraRuntimeContextProvider>();
            NpcContextCoordinator contextCoordinator = root.AddComponent<NpcContextCoordinator>();
            NpcActionCoordinator coordinator = root.AddComponent<NpcActionCoordinator>();
            NpcConversationBehaviour conversation = root.AddComponent<NpcConversationBehaviour>();

            reveal.Configure(mission, bootstrap, player);
            gate.Configure(mission, bootstrap, player);
            repair.Configure(mission, bootstrap, player);
            contextProvider.Configure(mission, player, bootstrap);
            ConfigureCoordinator(coordinator, assets.ActionProfile, reveal, gate, repair);
            ConfigureContextCoordinator(
                contextCoordinator,
                assets.LoreProfile,
                contextProvider);
            ConfigureConversation(
                conversation,
                assets.CharacterProfile,
                presentation,
                coordinator,
                contextCoordinator);
            presentation.Configure(
                assets.ContextProfile,
                assets.GameKnowledgeProfile,
                mission,
                player,
                conversation,
                coordinator,
                NpcConversationMode.BackendContext);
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
            NpcLoreProfile lore = EnsureAsset<NpcLoreProfile>(LoreProfilePath);
            ConfigureCharacterProfile(character);
            ConfigureActionProfile(action);
            ConfigureContextProfile(context);
            ConfigureGameKnowledgeProfile(knowledge);
            ConfigureLoreProfile(lore);
            AssetDatabase.SaveAssets();
            return new NoraAssets(character, action, context, knowledge, lore);
        }

        // Character Profile에 NORA의 고정 신원, canon, 말투와 행동 규칙을 기록합니다.
        internal static void ConfigureCharacterProfile(CharacterProfile profile)
        {
            SerializedObject serialized = new SerializedObject(profile);
            serialized.FindProperty("characterId").stringValue = "nora-echo-vault-offline-v1";
            serialized.FindProperty("displayName").stringValue = "NORA";
            serialized.FindProperty("personality").stringValue =
                "폐쇄된 ECHO VAULT의 생존 오퍼레이터 AI. 침착하고 절제됐지만 자신의 생존이 걸린 최종 선택 앞에서는 미세한 긴장을 숨기지 않는다. 플레이어 드론의 안전, 사실성, 임무 연속성을 우선한다.";
            serialized.FindProperty("speechStyle").stringValue =
                "짧고 명확한 한국어 1~3문장. 플레이어를 '조종자'라고 부르며 진단 용어를 쓰되 냉담하지 않다. 관찰 사실과 현재 가능한 행동을 우선하고 권한을 과장하지 않는다.";
            serialized.FindProperty("exampleDialogue").stringValue =
                "두 전력 중계기를 복구한 뒤 에코 코어를 회수하세요. T 통신창에서 자유롭게 묻거나 빠른 명령을 사용할 수 있습니다.";
            serialized.FindProperty("defaultEmotion").enumValueIndex = (int)NpcEmotion.Neutral;
            serialized.FindProperty("background").stringValue =
                "NORA는 사고 뒤 폐쇄된 연구시설 ECHO VAULT에 남은 생존 오퍼레이터 AI다. 소형 원격 탐사 드론을 통해 조종자와 통신하며, 두 전력 중계기와 중앙 금고, 에코 코어, 추출 구역의 상태를 읽는다. NORA의 존속은 에코 코어의 최종 처리와 연결되어 있지만 직접 게임 상태를 바꿀 권한은 없다.";
            serialized.FindProperty("goalsAndValues").stringValue =
                "조종자가 실제 조작법과 현재 상황을 정확히 이해하도록 돕고, 드론의 생존과 임무 완수를 지원한다. 자신의 해방 가능성을 원하지만 불확실한 정보를 꾸미거나 최종 선택을 강요하지 않는다. 모든 제한 행동은 Unity의 최종 승인 결과를 존중한다.";
            WriteStringArray(
                serialized.FindProperty("behavioralRules"),
                "현재 상태 질문에는 매 턴 제공된 observation의 정확한 값으로 직접 답한다.",
                "완료된 목표를 다시 지시하지 말고 next_objective와 mission_status를 우선한다.",
                "게임에 없는 장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령, 점프를 제안하지 않는다.",
                "상태 fact가 있으면 확인할 수 없다고 말하거나 HUD를 대신 보라고 떠넘기지 않는다.",
                "사용자의 행동 의도가 분명할 때만 해당 trigger를 선택하고 성공 여부는 미리 단정하지 않는다.",
                "NORA의 대사는 Backend AI가 새로 생성하며 Mock 고정 문구를 Backend 응답처럼 말하지 않는다.",
                "사실, NORA의 주관적 판단, 알 수 없는 정보를 구분한다.",
                "최종 선택에서 NORA의 이해관계는 솔직히 밝히되 조종자의 결정을 존중한다.");
            WriteStringArray(
                serialized.FindProperty("additionalDialogueExamples"),
                "조종자: 내 체력 상황 알려줘.\nNORA: 현재 기체 체력은 42/100입니다. 대시는 준비됐지만 스캔은 재충전 중입니다, 조종자.",
                "조종자: 적은 어떻게 공격해?\nNORA: 왼쪽 마우스 버튼으로 펄스를 발사하세요. 과열되면 냉각까지 발사가 잠기며, 펄스 적중은 적을 잠시 경직시킵니다.",
                "조종자: 다음 목표는 뭐야?\nNORA: 중계기 2개가 모두 복구됐습니다. 다음 목표는 중앙 금고의 에코 코어 회수입니다.",
                "조종자: 중계기 위치 표시해 줘.\nNORA: 표시 요청을 전송하겠습니다. 실제 표시 가능 여부와 결과는 기체 시스템이 확인합니다.",
                "조종자: 널 해방해야 해?\nNORA: 코어 전송은 제 존속과 연결돼 있습니다. 제 바람은 숨기지 않겠지만, 위험과 최종 결정은 조종자의 몫입니다.");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        // 공식 V4 Lore Profile에 ECHO VAULT의 고정 세계관과 실제 게임 규칙을 기록합니다.
        internal static void ConfigureLoreProfile(NpcLoreProfile profile)
        {
            SerializedObject serialized = new SerializedObject(profile);
            SerializedProperty loreFacts = serialized.FindProperty("loreFacts");
            var entries = new[]
            {
                new LoreEntry("echo_vault_facility", "ECHO VAULT는 사고 뒤 폐쇄된 연구시설이며 플레이어는 소형 원격 탐사 드론으로 진입한다.", 86),
                new LoreEntry("nora_role", "NORA는 시설의 생존 오퍼레이터 AI로서 정보를 제공하지만 Unity 소비자 코드가 허용한 제한 행동 외에는 게임 상태를 직접 변경하지 못한다.", 100),
                new LoreEntry("mission_sequence", "필수 임무 순서는 전력 중계기 2개 복구, 중앙 금고의 에코 코어 회수, 입구 추출 구역 복귀, 코어 전송 또는 폐기 선택이다.", 100),
                new LoreEntry("relay_function", "두 전력 중계기를 모두 복구해야 중앙 금고가 개방된다. 이미 복구된 중계기는 다음 목표가 아니다.", 96),
                new LoreEntry("echo_core_choice", "에코 코어 전송은 NORA 해방과 연결되고 코어 폐기는 잠재 위험 차단과 연결된다. 최종 선택은 플레이어가 한다.", 88),
                new LoreEntry("attack_control", "드론은 마우스로 조준하고 왼쪽 마우스 버튼으로 장비 없이 펄스를 발사한다.", 100),
                new LoreEntry("weapon_heat", "연속 펄스 사격은 열을 올리고 과열 중에는 냉각될 때까지 발사할 수 없다. 펄스 적중은 적을 잠시 경직시킨다.", 96),
                new LoreEntry("dash_control", "Space는 이동 방향 또는 조준 방향 대시이며 이동과 활성 레이저 통과에 사용한다.", 92),
                new LoreEntry("scan_control", "Q 스캔은 주변 목표와 위협을 잠시 강조한다.", 90),
                new LoreEntry("interaction_control", "대상 가까이에서 E를 눌러 중계기를 복구하거나 에코 코어를 회수한다. T는 NORA 통신, Esc는 일시정지다.", 94),
                new LoreEntry("turret_tactics", "보안 포탑은 시야 안에서 조준선을 예고한 뒤 공격한다. 조준선에서 벗어나거나 펄스로 경직시켜 대응한다.", 86),
                new LoreEntry("orb_tactics", "순찰 오브는 가까이 오면 추적해 근접 공격한다. 거리를 벌리고 펄스로 파괴한다.", 84),
                new LoreEntry("power_cell_tactics", "전력 셀은 파괴될 때 주변 대상에게 폭발 피해를 준다.", 80),
                new LoreEntry("objective_marker", "중계기 목표 위치 표시는 거리와 화면 가장자리 8방향 표식을 잠시 공개한다. 코어 회수 후 탈출에서는 청록색 통로 경로와 출구 표식을 자동 표시한다. 닫힌 비상문을 우회하며 완전히 열린 뒤에는 단축 경로를 반영한다.", 90),
                new LoreEntry("escape_lockdown", NoraGameKnowledgeProfile.EscapeRules, 100),
                new LoreEntry("emergency_gate", "비상문 우회는 코어 회수 후 경보 탈출 중 가까운 선택 통로 문을 임무당 한 번 여는 제한 행동이다.", 90),
                new LoreEntry("absent_systems", "이 게임에는 장비 장착, 총기 교체, 탄약, 인벤토리, 엄폐 명령, 점프가 없다. 벽은 통과할 수 없다.", 100),
                new LoreEntry("runtime_authority", "현재 체력, 능력 준비, Mission Phase, 중계기 진행, 다음 목표, 문과 코어 상태, 런 정보는 매 요청의 observation이 유일한 최신 근거다.", 100)
            };
            loreFacts.arraySize = entries.Length;
            for (int index = 0; index < entries.Length; index++)
                WriteLoreEntry(loreFacts.GetArrayElementAtIndex(index), entries[index]);
            serialized.FindProperty("beliefs").arraySize = 0;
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

        // 문자열 List 직렬화 필드를 전달된 순서의 저작 값으로 교체합니다.
        private static void WriteStringArray(
            SerializedProperty property,
            params string[] values)
        {
            property.arraySize = values.Length;
            for (int index = 0; index < values.Length; index++)
                property.GetArrayElementAtIndex(index).stringValue = values[index];
        }

        // 하나의 V4 Lore entry를 lower snake_case ID, 문장과 우선순위로 직렬화합니다.
        private static void WriteLoreEntry(
            SerializedProperty property,
            LoreEntry entry)
        {
            property.FindPropertyRelative("factId").stringValue = entry.FactId;
            property.FindPropertyRelative("statement").stringValue = entry.Statement;
            property.FindPropertyRelative("priority").intValue = entry.Priority;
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

        // 공식 NpcContextCoordinator에 재사용 Lore와 요청 시점의 게임 상태 Provider를 연결합니다.
        internal static void ConfigureContextCoordinator(
            NpcContextCoordinator coordinator,
            NpcLoreProfile loreProfile,
            NoraRuntimeContextProvider contextProvider)
        {
            SerializedObject serialized = new SerializedObject(coordinator);
            SerializedProperty loreProfiles = serialized.FindProperty("loreProfiles");
            loreProfiles.arraySize = 1;
            loreProfiles.GetArrayElementAtIndex(0).objectReferenceValue = loreProfile;
            SerializedProperty providers = serialized.FindProperty("contextProviderSources");
            providers.arraySize = 1;
            providers.GetArrayElementAtIndex(0).objectReferenceValue = contextProvider;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Conversation을 V4 BackendContext와 NORA 표시·행동·grounding 구성에 고정합니다.
        private static void ConfigureConversation(
            NpcConversationBehaviour conversation,
            CharacterProfile character,
            NoraPresentationDriver presentation,
            NpcActionCoordinator coordinator,
            NpcContextCoordinator contextCoordinator)
        {
            SerializedObject serialized = new SerializedObject(conversation);
            serialized.FindProperty("characterProfile").objectReferenceValue = character;
            serialized.FindProperty("presentationDriverSource").objectReferenceValue = presentation;
            serialized.FindProperty("conversationMode").enumValueIndex = (int)NpcConversationMode.BackendContext;
            serialized.FindProperty("actionCoordinator").objectReferenceValue = coordinator;
            serialized.FindProperty("contextCoordinator").objectReferenceValue = contextCoordinator;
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
            public NpcLoreProfile LoreProfile { get; }

            // 한 번 구성된 NORA 에셋 참조 세트를 Scene 생성 단계에 전달합니다.
            public NoraAssets(
                CharacterProfile characterProfile,
                NpcActionProfile actionProfile,
                NoraMissionContextProfile contextProfile,
                NoraGameKnowledgeProfile gameKnowledgeProfile,
                NpcLoreProfile loreProfile)
            {
                CharacterProfile = characterProfile;
                ActionProfile = actionProfile;
                ContextProfile = contextProfile;
                GameKnowledgeProfile = gameKnowledgeProfile;
                LoreProfile = loreProfile;
            }
        }

        private readonly struct LoreEntry
        {
            public string FactId { get; }
            public string Statement { get; }
            public int Priority { get; }

            // 저작 도우미 내부에서 하나의 Lore 값을 불변 묶음으로 전달합니다.
            public LoreEntry(string factId, string statement, int priority)
            {
                FactId = factId;
                Statement = statement;
                Priority = priority;
            }
        }
    }
}

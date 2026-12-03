using System.Linq;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class NoraOfflineConfigurationEditModeTests
    {
        private const string CharacterProfilePath =
            "Assets/Game/Content/Nora/NoraCharacterProfile.asset";
        private const string ActionProfilePath =
            "Assets/Game/Content/Nora/NoraActionProfile.asset";
        private const string ContextProfilePath =
            "Assets/Game/Content/Nora/NoraMissionContextProfile.asset";
        private const string GameKnowledgeProfilePath =
            "Assets/Game/Content/Nora/NoraGameKnowledgeProfile.asset";
        private const string LoreProfilePath =
            "Assets/Game/Content/Nora/NoraLoreProfile.asset";

        // Player에 포함되는 패널 자산이 기본 테마와 ICU 텍스트 데이터 의존성을 보존하는지 검증합니다.
        [Test]
        public void ChatRuntimeTheme_ImportsDefaultControlsFromResources()
        {
            ThemeStyleSheet theme = Resources.Load<ThemeStyleSheet>("Nora/NoraRuntimeTheme");
            Assert.That(theme, Is.Not.Null);
            string assetPath = AssetDatabase.GetAssetPath(theme);
            Assert.That(assetPath, Is.EqualTo("Assets/Game/Resources/Nora/NoraRuntimeTheme.tss"));
            Assert.That(System.IO.File.ReadAllText(assetPath), Does.Contain("@import url(\"unity-theme://default\")"));
            PanelSettings panel = Resources.Load<PanelSettings>("Nora/NoraRuntimePanelSettings");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.themeStyleSheet, Is.SameAs(theme));
            Assert.That(panel.scaleMode, Is.EqualTo(PanelScaleMode.ConstantPixelSize));
            using (var serialized = new SerializedObject(panel))
                Assert.That(serialized.FindProperty("m_ICUDataAsset").objectReferenceValue, Is.Not.Null);
        }

        // NORA Character Profile이 V4 canon, 행동 규칙과 대화 예시를 모두 갖췄는지 검증합니다.
        [Test]
        public void CharacterProfile_IsValidGroundedNoraProfile()
        {
            CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(CharacterProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryValidate(out string error), Is.True, error);
            Assert.That(profile.CharacterId, Is.EqualTo("nora-echo-vault-offline-v1"));
            Assert.That(profile.DisplayName, Is.EqualTo("NORA"));
            Assert.That(profile.ExampleDialogue, Does.Contain("두 전력 중계기"));
            Assert.That(profile.DefaultEmotion, Is.EqualTo(NpcEmotion.Neutral));
            Assert.That(profile.Background, Does.Contain("ECHO VAULT"));
            Assert.That(profile.Background, Does.Contain("에코 코어"));
            Assert.That(profile.GoalsAndValues, Does.Contain("최종 선택"));
            Assert.That(profile.BehavioralRules.Count, Is.GreaterThanOrEqualTo(8));
            Assert.That(profile.BehavioralRules, Has.Some.Contains("observation"));
            Assert.That(profile.AdditionalDialogueExamples.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(profile.AdditionalDialogueExamples, Has.Some.Contains("42/100"));
        }

        // Action Profile이 정확한 세 ID, Mock 문구와 결정적 우선순위를 보존하는지 검증합니다.
        [Test]
        public void ActionProfile_HasExactBoundedBindings()
        {
            NpcActionProfile profile = AssetDatabase.LoadAssetAtPath<NpcActionProfile>(ActionProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryValidate(out string error), Is.True, error);
            var definitions = profile.CreateDefinitions();
            Assert.That(definitions.Count, Is.EqualTo(3));
            CollectionAssert.AreEquivalent(
                new[]
                {
                    NoraActionIds.RevealNearestRelay,
                    NoraActionIds.OpenEmergencyGate,
                    NoraActionIds.EmergencyRepair
                },
                definitions.Select(definition => definition.ActionId));
            Assert.That(
                definitions.Single(definition => definition.ActionId == NoraActionIds.RevealNearestRelay)
                    .ExampleUserText,
                Is.EqualTo(NoraActionIds.RevealNearestRelayText));
            Assert.That(
                definitions.All(definition => definition.ConditionDescription.Contains("CanExecute")),
                Is.True,
                "Backend는 사용자 의도만 분류하고 게임 상태 승인은 소비자 CanExecute에 맡겨야 합니다.");
            Assert.That(
                definitions.Single(definition => definition.ActionId == NoraActionIds.OpenEmergencyGate)
                    .Priority,
                Is.EqualTo(300));
            Assert.That(
                definitions.Single(definition => definition.ActionId == NoraActionIds.EmergencyRepair)
                    .Priority,
                Is.EqualTo(200));
        }

        // 모든 미션 단계가 백엔드 없이 표시할 필수 한국어 안내문을 갖는지 검증합니다.
        [Test]
        public void MissionContext_CoversEveryMissionPhase()
        {
            NoraMissionContextProfile profile =
                AssetDatabase.LoadAssetAtPath<NoraMissionContextProfile>(ContextProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryValidate(out string error), Is.True, error);
            for (MissionPhase phase = MissionPhase.Briefing;
                 phase <= MissionPhase.Completed;
                 phase++)
            {
                Assert.That(profile.GetGuidance(phase), Is.Not.Empty, phase.ToString());
            }
        }

        // 공식 V4 Lore와 Runtime observation이 실제 상태·조작법을 제한된 snapshot으로 구성하는지 검증합니다.
        [Test]
        public void GroundingProfiles_BuildOfficialV4SnapshotAndAccurateFallbackAnswers()
        {
            NoraGameKnowledgeProfile profile =
                AssetDatabase.LoadAssetAtPath<NoraGameKnowledgeProfile>(GameKnowledgeProfilePath);
            Assert.That(profile, Is.Not.Null);
            NpcLoreProfile lore = AssetDatabase.LoadAssetAtPath<NpcLoreProfile>(LoreProfilePath);
            Assert.That(lore, Is.Not.Null);
            Assert.That(lore.TryCreateFacts(out var loreFacts, out string loreError), Is.True, loreError);
            Assert.That(loreFacts.Count, Is.EqualTo(18));
            Assert.That(loreFacts.Any(fact => fact.FactId == "escape_lockdown"), Is.True);
            Assert.That(loreFacts.Any(fact =>
                fact.FactId == "absent_systems" && fact.Statement.Contains("장비 장착")), Is.True);
            Assert.That(loreFacts.Any(fact =>
                fact.FactId == "mission_sequence" && fact.Statement.Contains("코어 회수")), Is.True);

            CharacterProfile character =
                AssetDatabase.LoadAssetAtPath<CharacterProfile>(CharacterProfilePath);
            var snapshot = new NoraGameContextSnapshot
            {
                snapshotId = "snapshot-test",
                health = 42f,
                maxHealth = 100f,
                alive = true,
                weaponHeatPercent = 25,
                weaponReady = true,
                dashReady = true,
                scanReady = false,
                missionPhase = MissionPhase.VaultUnlocked.ToString(),
                relaysRestored = 2,
                relaysRequired = 2,
                nextObjective = "금고의 에코 코어 회수",
                runKind = "Representative",
                runSeed = EchoVaultStageContract.Seed
            };

            var combinedFacts = loreFacts
                .Concat(NoraRuntimeContextProvider.CreateFacts(snapshot))
                .ToArray();
            NpcGroundingSnapshot grounding = NpcContextAssembler.CreateSnapshot(
                character.Background,
                character.GoalsAndValues,
                character.BehavioralRules,
                character.AdditionalDialogueExamples,
                combinedFacts,
                out var omittedIds);
            Assert.That(grounding.Revision, Does.StartWith("ctx-"));
            Assert.That(grounding.Facts.Count, Is.EqualTo(31));
            Assert.That(grounding.Facts.Any(fact => fact.FactId == "escape_status"), Is.True);
            Assert.That(omittedIds, Is.Empty);
            Assert.That(grounding.Facts.Any(fact =>
                fact.FactId == "player_health" && fact.Statement.Contains("42/100")), Is.True);
            Assert.That(grounding.Facts.Any(fact =>
                fact.FactId == "next_objective" && fact.Statement.Contains("에코 코어")), Is.True);
            Assert.That(grounding.Facts.Any(fact =>
                fact.FactId == "attack_control" && fact.Statement.Contains("왼쪽 마우스 버튼")), Is.True);

            Assert.That(profile.TryCreateLocalAnswer("적은 어떻게 공격해?", snapshot, out string combat), Is.True);
            Assert.That(combat, Does.Contain("왼쪽 마우스 버튼"));
            Assert.That(combat, Does.Not.Contain("장비를 장착"));
            Assert.That(profile.TryCreateLocalAnswer("내 체력 상황 알려줘", snapshot, out string health), Is.True);
            Assert.That(health, Does.Contain("42/100"));
            Assert.That(profile.TryCreateLocalAnswer("내 다음 목표는 뭐야?", snapshot, out string objective), Is.True);
            Assert.That(objective, Does.Contain("에코 코어"));
        }
    }
}

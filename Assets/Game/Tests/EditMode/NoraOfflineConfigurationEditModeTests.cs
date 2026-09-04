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

        // NORA Character Profile이 오프라인 요청에 필요한 고정 신원과 대사를 모두 갖췄는지 검증합니다.
        [Test]
        public void CharacterProfile_IsValidNoraOfflineProfile()
        {
            CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(CharacterProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryValidate(out string error), Is.True, error);
            Assert.That(profile.CharacterId, Is.EqualTo("nora-echo-vault-offline-v1"));
            Assert.That(profile.DisplayName, Is.EqualTo("NORA"));
            Assert.That(profile.ExampleDialogue, Does.Contain("두 전력 중계기"));
            Assert.That(profile.DefaultEmotion, Is.EqualTo(NpcEmotion.Neutral));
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

        // 정적 지식과 질문별 Backend AI grounding이 실제 상태·조작법을 정확히 제한하는지 검증합니다.
        [Test]
        public void GameKnowledge_BuildsQuestionGroundingAndAccurateFallbackAnswers()
        {
            NoraGameKnowledgeProfile profile =
                AssetDatabase.LoadAssetAtPath<NoraGameKnowledgeProfile>(GameKnowledgeProfilePath);
            Assert.That(profile, Is.Not.Null);
            var snapshot = new NoraGameContextSnapshot
            {
                snapshotId = "snapshot-test",
                health = 42f,
                maxHealth = 100f,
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

            string context = profile.BuildTrustedContext(snapshot, "내 체력 상황 알려줘");
            Assert.That(context, Does.Contain("trusted_game_runtime"));
            Assert.That(context, Does.Contain("\"health\":42"));
            Assert.That(context, Does.Contain("왼쪽 마우스 버튼"));
            Assert.That(NoraGameContextSnapshot.TryReadSnapshotId(context, out string snapshotId), Is.True);
            Assert.That(snapshotId, Is.EqualTo("snapshot-test"));
            NoraTrustedGameContextEnvelope healthEnvelope =
                JsonUtility.FromJson<NoraTrustedGameContextEnvelope>(context);
            Assert.That(healthEnvelope.schema, Is.EqualTo(2));
            Assert.That(healthEnvelope.responseGrounding.generationMode, Is.EqualTo("backend_ai"));
            Assert.That(healthEnvelope.responseGrounding.topic, Is.EqualTo("current_player_status"));
            Assert.That(healthEnvelope.responseGrounding.requiredFacts, Does.Contain("현재 체력=42"));
            Assert.That(healthEnvelope.responseGrounding.requiredFacts, Does.Contain("최대 체력=100"));

            string objectiveContext = profile.BuildTrustedContext(snapshot, "내 다음 목표는 뭐야?");
            NoraTrustedGameContextEnvelope objectiveEnvelope =
                JsonUtility.FromJson<NoraTrustedGameContextEnvelope>(objectiveContext);
            Assert.That(objectiveEnvelope.responseGrounding.topic, Is.EqualTo("current_objective"));
            Assert.That(objectiveEnvelope.responseGrounding.requiredFacts,
                Does.Contain("중계기 진행=2/2"));
            Assert.That(objectiveEnvelope.responseGrounding.requiredFacts,
                Does.Contain("현재 다음 목표=금고의 에코 코어 회수"));

            string combatContext = profile.BuildTrustedContext(snapshot, "적은 어떻게 공격해?");
            NoraTrustedGameContextEnvelope combatEnvelope =
                JsonUtility.FromJson<NoraTrustedGameContextEnvelope>(combatContext);
            Assert.That(combatEnvelope.responseGrounding.topic, Is.EqualTo("combat_and_enemies"));
            Assert.That(combatEnvelope.responseGrounding.requiredFacts,
                Does.Contain("플레이어 공격 입력=왼쪽 마우스 버튼"));
            Assert.That(combatEnvelope.responseGrounding.forbiddenClaims,
                Has.Some.Contains("장비 장착"));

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

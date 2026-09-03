using System.Collections;
using System.Linq;
using AiCharacterKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M5PresentationPlayModeTests
    {
        private GameVerificationFacade facade;
        private EditorInputTestScope inputScope;

        // 실제 대표 Scene과 M5 서비스가 준비된 뒤 전투 AI만 격리해 연출·입력 계약을 검사합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            inputScope = new EditorInputTestScope();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            for (int frame = 0; frame < 240; frame++)
            {
                facade = Object.FindAnyObjectByType<GameVerificationFacade>();
                if (facade != null && facade.Stage != null && facade.Stage.IsReady) break;
                yield return null;
            }
            Assert.That(facade, Is.Not.Null);
            Assert.That(facade.Stage.IsReady, Is.True);
            foreach (SecurityTurret turret in Object.FindObjectsByType<SecurityTurret>()) turret.enabled = false;
            foreach (PatrolOrb orb in Object.FindObjectsByType<PatrolOrb>()) orb.enabled = false;
            foreach (LaserGrid laser in Object.FindObjectsByType<LaserGrid>()) { laser.SetActiveState(false); laser.enabled = false; }
            facade.Session.SetPaused(false);
            facade.Session.ResetOptions();
            facade.BeginMission();
            yield return null;
            yield return null;
        }

        // 실패 여부와 관계없이 시간·옵션·가상 입력 정책을 되돌려 다른 테스트에 상태를 남기지 않습니다.
        [TearDown]
        public void TearDown()
        {
            if (GameSessionController.Instance != null)
            {
                GameSessionController.Instance.SetPaused(false);
                GameSessionController.Instance.ResetOptions();
            }
            inputScope?.Dispose();
            inputScope = null;
        }

        // 공개 부트 스냅샷이 실제 Stage·서비스·풀 용량과 일치하는지 검사합니다.
        [UnityTest]
        public IEnumerator BootFacade_ObservesRealStageAndSingleOwnedServices()
        {
            GameVerificationSnapshot snapshot = facade.Capture();
            Assert.That(snapshot.stageId, Is.EqualTo(EchoVaultStageContract.StageId));
            Assert.That(snapshot.seed, Is.EqualTo(EchoVaultStageContract.Seed));
            Assert.That(snapshot.finalHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
            Assert.That(snapshot.stableIds.Length, Is.EqualTo(18));
            Assert.That(snapshot.boundContents, Is.EqualTo(16));
            Assert.That(snapshot.effectCapacity, Is.EqualTo(32));
            Assert.That(snapshot.soundCapacity, Is.EqualTo(16));
            Assert.That(snapshot.endingPlaying, Is.False);
            Assert.That(snapshot.environment, Is.EqualTo("Normal"));
            Assert.That(Object.FindObjectsByType<MissionVfxController>().Length, Is.EqualTo(1));
            Assert.That(MissionUiLayout.FeedbackBanner.Overlaps(MissionUiLayout.InteractionPrompt), Is.False);
            Assert.That(MissionUiLayout.FeedbackBanner.yMax + 8f, Is.LessThanOrEqualTo(MissionUiLayout.InteractionPrompt.yMin));
            Assert.That(MissionUiLayout.ObjectiveMarkerMaximumY + 36f, Is.LessThan(MissionUiLayout.FeedbackBanner.yMin));
            yield return null;
        }

        // 정지 중 시간·이동·공격·상호작용·피해·NORA 행동이 모두 부작용 없이 동결되는지 검사합니다.
        [UnityTest]
        public IEnumerator Pause_FreezesGameplayAndRejectsLateNoraAction()
        {
            PlayerDroneController player = facade.Player;
            DamageReceiver health = player.GetComponent<DamageReceiver>();
            Vector3 position = player.transform.position;
            float clock = facade.Session.RunSeconds;
            NoraPresentationDriver nora = Object.FindAnyObjectByType<NoraPresentationDriver>();
            facade.Session.SetPaused(true);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(AudioListener.pause, Is.True);
            Assert.That(nora.IsTextEntryFocused, Is.False);
            Assert.That(player.Weapon.TryFire(), Is.False);
            Assert.That(player.Dash.TryStartDash(Vector3.forward), Is.False);
            Assert.That(player.Scanner.TryScan(), Is.False);
            Assert.That(player.Interactor.TryInteract(), Is.False);
            Assert.That(health.TakeDamage(30f, null), Is.False);
            Assert.That(facade.Stage.ContentBinder.FindByStableId(EchoVaultStageContract.RelayAStableId)
                .GetComponent<RelayGimmick>().CompleteActivation(), Is.False);
            var request = nora.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            float timeout = Time.realtimeSinceStartup + 5f;
            while (!request.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(request.IsCompletedSuccessfully, Is.True);
            Assert.That(request.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(facade.Session.RunSeconds, Is.EqualTo(clock));
            Assert.That(player.transform.position, Is.EqualTo(position));
            Assert.That(Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>().ExecutionCount, Is.Zero);
            facade.Session.SetPaused(false);
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(AudioListener.pause, Is.False);
            Assert.That(player.Scanner.TryScan(), Is.True);
        }

        // 실제 Input System Esc 입력으로 정지·재개가 한 번씩만 전환되는지 검사합니다.
        [UnityTest]
        public IEnumerator EscapeInput_TogglesPauseWithoutSameFrameReopening()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("M5PauseKeyboard");
            try
            {
                yield return TapEscape(keyboard);
                Assert.That(facade.Session.IsPaused, Is.True);
                yield return TapEscape(keyboard);
                Assert.That(facade.Session.IsPaused, Is.False);
                yield return null;
                Assert.That(facade.Session.IsPaused, Is.False);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        // 포커스 복귀는 자동 재개하지 않으며 사용자의 재개 후에만 입력이 돌아오는지 검사합니다.
        [UnityTest]
        public IEnumerator FocusLoss_RequiresExplicitResumeAndReleasesChat()
        {
            facade.Session.HandleFocusState(false);
            Assert.That(facade.Session.IsPaused, Is.True);
            Assert.That(facade.Session.IsFocusPause, Is.True);
            facade.Session.HandleFocusState(true);
            yield return null;
            Assert.That(facade.Session.IsPaused, Is.True);
            facade.Session.SetPaused(false);
            yield return null;
            Assert.That(facade.Session.IsPaused, Is.False);
            Assert.That(Object.FindAnyObjectByType<NoraPresentationDriver>().IsTextEntryFocused, Is.False);
        }

        // 반복 효과가 고정 풀을 넘지 않고 수명 뒤 회수되며 옵션 0은 연출을 투명하게 만드는지 검사합니다.
        [UnityTest]
        public IEnumerator Effects_AreBoundedExpireAndRespectAccessibilityOptions()
        {
            Vector3 point = facade.Player.transform.position;
            for (int index = 0; index < 80; index++) MissionFeedback.Emit(MissionCue.PowerCellBurst, point);
            yield return null;
            Assert.That(facade.Effects.ActiveCount, Is.LessThanOrEqualTo(32));
            Assert.That(facade.Effects.PeakActiveCount, Is.LessThanOrEqualTo(32));
            Assert.That(facade.Effects.RecycledCount, Is.GreaterThan(0));
            Assert.That(facade.Effects.GetComponentsInChildren<ParticleSystem>().Length, Is.EqualTo(32));
            Assert.That(facade.Effects.GetComponentsInChildren<Collider>(), Is.Empty);
            PresentationOptions options = facade.Session.Options;
            options.effectIntensity = 0f;
            options.cameraFeedback = 0f;
            options.reduceFlashes = true;
            facade.Session.ApplyOptions(options);
            MissionFeedback.Emit(MissionCue.PlayerHit, point);
            yield return null;
            Assert.That(facade.Effects.LastEffectOpacity, Is.Zero);
            Assert.That(Object.FindAnyObjectByType<TopDownCameraController>().FeedbackOffsetMagnitude, Is.Zero);
            yield return new WaitForSeconds(1.2f);
            Assert.That(facade.Effects.ActiveCount, Is.Zero);
        }

        // 실제 스캔·발사·대시가 각각 한 번 연출·음향 신호를 발행하고 통계를 기록하는지 검사합니다.
        [UnityTest]
        public IEnumerator GameplayActions_ProduceRealVisualAndAudioFeedback()
        {
            int sounds = facade.Audio.CueCount;
            Assert.That(facade.Player.Scanner.TryScan(), Is.True);
            Assert.That(facade.Player.Weapon.Fire(Vector3.forward), Is.True);
            Assert.That(facade.Player.Dash.TryStartDash(Vector3.right), Is.True);
            yield return null;
            yield return null;
            Assert.That(facade.Effects.CountFor(MissionCue.Scan), Is.EqualTo(1));
            Assert.That(facade.Effects.CountFor(MissionCue.Pulse), Is.EqualTo(1));
            Assert.That(facade.Effects.CountFor(MissionCue.Dash), Is.EqualTo(1));
            Assert.That(facade.Audio.CueCount, Is.GreaterThanOrEqualTo(sounds + 3));
            Assert.That(facade.Session.ShotsFired, Is.EqualTo(1));
            Assert.That(facade.Session.ScansUsed, Is.EqualTo(1));
            Assert.That(facade.Session.DashesUsed, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<TopDownCameraController>().FeedbackOffsetMagnitude,
                Is.GreaterThan(0f));
            Assert.That(Object.FindAnyObjectByType<TopDownCameraController>().FeedbackOffsetMagnitude,
                Is.LessThanOrEqualTo(TopDownCameraController.MaximumFeedbackOffset));
        }

        // 소비자 Binder의 절대 선 굵기가 M5 배율에 중복 적용되지 않으며 비활성 포탑은 선을 숨깁니다.
        [UnityTest]
        public IEnumerator TurretTelegraph_NormalizesConsumerWidthAndHidesWhenDisabled()
        {
            foreach (SecurityTurret turret in Object.FindObjectsByType<SecurityTurret>())
            {
                LineRenderer line = turret.GetComponentInChildren<LineRenderer>(true);
                Assert.That(line.widthCurve.Evaluate(0f), Is.EqualTo(1f).Within(0.001f));
                Assert.That(line.widthCurve.Evaluate(1f), Is.EqualTo(0.6f).Within(0.001f));
                Assert.That(line.sharedMaterial, Is.SameAs(MissionPresentationProfile.LoadRequired().beamMaterial));
                Assert.That(line.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                Assert.That(line.enabled, Is.False);
            }
            yield return null;
        }

        // 정상·부분 복구·전체 복구·경보의 구역 조명과 음악 레이어 전환을 실제 목표로 검사합니다.
        [UnityTest]
        public IEnumerator RelayAndCore_TransitionRegionLightsAndAlarmMusic()
        {
            MissionEnvironmentController environment = Object.FindAnyObjectByType<MissionEnvironmentController>();
            Assert.That(environment.EnvironmentState, Is.EqualTo("Normal"));
            Assert.That(environment.RestoredLightCount, Is.EqualTo(2));
            Assert.That(facade.Stage.ContentBinder.FindByStableId(EchoVaultStageContract.RelayAStableId).GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(environment.RestoredRegionCount, Is.EqualTo(1));
            Assert.That(environment.EnvironmentState, Is.EqualTo("Restored"));
            Assert.That(environment.RestoredBlend, Is.GreaterThan(0f));
            Assert.That(facade.Stage.ContentBinder.FindByStableId(EchoVaultStageContract.RelayBStableId).GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            Assert.That(Object.FindAnyObjectByType<VaultCoreObjective>().Acquire(), Is.True);
            yield return new WaitForSeconds(1.7f);
            Assert.That(environment.EnvironmentState, Is.EqualTo("Alarm"));
            Assert.That(environment.IsAlarmActive, Is.True);
            Assert.That(facade.Audio.AlarmBlend, Is.EqualTo(1f));
            Assert.That(facade.Audio.AlarmVolume, Is.GreaterThan(0f));
            Assert.That(facade.Effects.CountFor(MissionCue.RelayRestored), Is.EqualTo(2));
        }

        // 음소거·재시작 옵션 유지와 정지 중 재시작의 시간·풀 초기화를 검사합니다.
        [UnityTest]
        public IEnumerator RestartFromPausedOptions_RestoresTimeAndKeepsOnlySessionPreferences()
        {
            facade.Player.Scanner.TryScan();
            PresentationOptions options = facade.Session.Options;
            options.masterVolume = 0f;
            options.cameraFeedback = 0f;
            facade.Session.ApplyOptions(options);
            yield return null;
            Assert.That(facade.Audio.ExplorationVolume, Is.Zero);
            Assert.That(facade.Audio.AlarmVolume, Is.Zero);
            GameVerificationFacade previous = facade;
            facade.Session.SetOptionsOpen(true);
            facade.Restart();
            for (int frame = 0; frame < 240; frame++)
            {
                yield return null;
                facade = Object.FindAnyObjectByType<GameVerificationFacade>();
                if (facade != null && !ReferenceEquals(facade, previous) && facade.Stage.IsReady) break;
            }
            yield return null;
            Assert.That(facade, Is.Not.SameAs(previous));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(AudioListener.pause, Is.False);
            Assert.That(facade.Session.IsPaused, Is.False);
            Assert.That(facade.Session.Options.masterVolume, Is.Zero);
            Assert.That(facade.Session.ScansUsed, Is.Zero);
            Assert.That(facade.Effects.ActiveCount, Is.Zero);
            Assert.That(facade.Ending.IsPlaying, Is.False);
            Assert.That(facade.Capture().stableIds.Length, Is.EqualTo(18));
        }

        // 두 결과는 게임 완료를 즉시 기록하되 24초 연출과 건너뛰기 조건을 독립적으로 유지합니다.
        [UnityTest]
        public IEnumerator Ending_SeparatesMissionCompletionFromPresentationAndStopsCombat()
        {
            foreach (RelayGimmick relay in Object.FindObjectsByType<RelayGimmick>()) Assert.That(relay.CompleteActivation(), Is.True);
            Assert.That(Object.FindAnyObjectByType<VaultCoreObjective>().Acquire(), Is.True);
            Assert.That(Object.FindAnyObjectByType<ExtractionZone>().TryExtract(facade.Player.gameObject), Is.True);
            Assert.That(facade.ChooseEnding(MissionFinalChoice.ReleaseNora), Is.True);
            Assert.That(MissionDirector.Instance.Phase, Is.EqualTo(MissionPhase.Completed));
            Assert.That(facade.Ending.IsPlaying, Is.True);
            Assert.That(facade.Ending.Duration, Is.EqualTo(24f));
            Assert.That(facade.Ending.Skip(), Is.False);
            Assert.That(facade.Player.GetComponent<DamageReceiver>().TakeDamage(999f, null), Is.False);
            Assert.That(facade.Player.Weapon.TryFire(), Is.False);
            yield return new WaitForSeconds(2.1f);
            Assert.That(facade.Ending.Skip(), Is.True);
            Assert.That(facade.Ending.IsFinished, Is.True);
            Assert.That(facade.Ending.IsPlaying, Is.False);
            Assert.That(MissionDirector.Instance.FinalChoice, Is.EqualTo(MissionFinalChoice.ReleaseNora));
        }

        // 가상 장치의 누름·뗌을 실제 입력 루프에 전달하며 운영체제 키보드는 건드리지 않습니다.
        private static IEnumerator TapEscape(Keyboard keyboard)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}

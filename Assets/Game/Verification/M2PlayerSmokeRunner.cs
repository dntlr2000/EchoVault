using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class M2PlayerSmokeRunner : MonoBehaviour
    {
        private const string SmokeArgument = "-m2Smoke";
        private const string ScreenshotDirectoryArgument = "-m2ScreenshotDirectory";

        // M2 검증 플래그가 있으면 저장된 M7 진행도와 무관하게 대표 Baked Run을 선택합니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void PrepareRepresentativeSmokeRun()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (!ContainsArgument(arguments, SmokeArgument))
                return;
            EchoVaultRunProgression.ClearForTests();
            EchoVaultRunCoordinator.RequestRepresentativeRun();
        }

        // 명령줄에 M2 검증 인자가 있을 때만 자동 Baked Stage 시나리오를 시작합니다.
        private IEnumerator Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (!ContainsArgument(arguments, SmokeArgument))
                yield break;

            string screenshotDirectory = ReadArgumentValue(
                arguments,
                ScreenshotDirectoryArgument,
                Path.Combine(Application.persistentDataPath, "M2Smoke"));
            Directory.CreateDirectory(screenshotDirectory);
            yield return RunSmokeScenario(screenshotDirectory);
        }

        // Baked Stage 준비, 전체 임무, RunState 제거 기록과 최종 선택을 Player에서 검증합니다.
        private IEnumerator RunSmokeScenario(string screenshotDirectory)
        {
            DungeonStageBootstrap bootstrap = FindAnyObjectByType<DungeonStageBootstrap>();
            for (int frame = 0; frame < 300 && bootstrap != null &&
                 !bootstrap.IsReady && string.IsNullOrEmpty(bootstrap.FailureMessage); frame++)
            {
                yield return null;
            }
            if (bootstrap == null || !bootstrap.IsReady)
            {
                FailAndQuit(
                    "Baked Stage bootstrap failed: " +
                    (bootstrap != null ? bootstrap.FailureMessage : "missing"));
                yield break;
            }

            GameFlowController flow = FindAnyObjectByType<GameFlowController>();
            MissionDirector director = FindAnyObjectByType<MissionDirector>();
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            if (flow == null || director == null || player == null || bootstrap.ContentBinder == null)
            {
                FailAndQuit("필수 M2 장면 구성요소를 찾지 못했습니다.");
                yield break;
            }

            flow.StartMissionImmediately();
            yield return CaptureScreenshot(Path.Combine(screenshotDirectory, "M2_Normal.png"));

            IReadOnlyList<DungeonSpawnIdentity> relayIdentities =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey);
            if (relayIdentities.Count != 2 ||
                !CompleteRelay(relayIdentities[0]) ||
                !CompleteRelay(relayIdentities[1]) ||
                director.Phase != MissionPhase.VaultUnlocked)
            {
                FailAndQuit("Baked Stage 중계기 두 개를 완료하지 못했습니다.");
                yield break;
            }

            DungeonSpawnIdentity coreIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId);
            VaultCoreObjective core =
                coreIdentity != null ? coreIdentity.GetComponent<VaultCoreObjective>() : null;
            if (core == null || !core.Acquire() || director.Phase != MissionPhase.AlarmEscape)
            {
                FailAndQuit("Baked Stage 코어 회수 또는 경보 전환에 실패했습니다.");
                yield break;
            }
            player.TeleportTo(coreIdentity.transform.position + Vector3.up * 0.2f);
            yield return new WaitForSeconds(0.35f);
            yield return CaptureScreenshot(Path.Combine(screenshotDirectory, "M2_Alarm.png"));

            if (!RemoveAndVerifyRunState(bootstrap, EchoVaultStageContract.TurretKey) ||
                !RemoveAndVerifyRunState(bootstrap, EchoVaultStageContract.PowerCellKey))
            {
                FailAndQuit("Enemy/Destructible Stable ID 제거 기록에 실패했습니다.");
                yield break;
            }
            yield return null;

            DungeonSpawnIdentity extractionIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            ExtractionZone extraction = extractionIdentity != null
                ? extractionIdentity.GetComponent<ExtractionZone>()
                : null;
            if (extractionIdentity != null)
                player.TeleportTo(extractionIdentity.transform.position + Vector3.up * 0.2f);
            bool completed = extraction != null &&
                             extraction.TryExtract(player.gameObject) &&
                             director.ResolveFinalChoice(MissionFinalChoice.ReleaseNora) &&
                             director.Phase == MissionPhase.Completed;
            if (!completed)
            {
                FailAndQuit("Baked Stage 추출 또는 최종 선택 완료에 실패했습니다.");
                yield break;
            }

            int removedCount = bootstrap.Generator.ActiveRunState != null
                ? bootstrap.Generator.ActiveRunState.removedSpawnIds.Count
                : 0;
            Debug.Log(
                "[M2-SMOKE] PASS stageId=" + EchoVaultStageContract.StageId +
                " final=" + bootstrap.CurrentStage.FinalBlueprintHash +
                " bound=" + bootstrap.ContentBinder.LastReport.BoundObjectCount +
                " removed=" + removedCount +
                " phase=" + director.Phase);
            yield return null;
            Application.Quit(0);
        }

        // Relay Stable spawn의 기존 M1 컴포넌트를 찾아 즉시 활성화합니다.
        private static bool CompleteRelay(DungeonSpawnIdentity identity)
        {
            RelayGimmick relay = identity != null ? identity.GetComponent<RelayGimmick>() : null;
            return relay != null && relay.CompleteActivation();
        }

        // 첫 대상의 DamageReceiver를 소진하고 Generator RunState에 Stable ID가 기록됐는지 확인합니다.
        private static bool RemoveAndVerifyRunState(
            DungeonStageBootstrap bootstrap,
            string contentKey)
        {
            IReadOnlyList<DungeonSpawnIdentity> identities =
                bootstrap.ContentBinder.FindByContentKey(contentKey);
            if (identities.Count == 0 || identities[0] == null)
                return false;
            string stableId = identities[0].SpawnId;
            DamageReceiver receiver = identities[0].GetComponent<DamageReceiver>();
            if (receiver == null || !receiver.TakeDamage(10000f, bootstrap.gameObject))
                return false;
            DungeonRunState state = bootstrap.Generator.ActiveRunState;
            return state != null && state.removedSpawnIds != null &&
                   state.removedSpawnIds.Contains(stableId);
        }

        // 활성 카메라를 오프스크린 텍스처에 렌더링해 정상·경보 PNG를 저장합니다.
        private static IEnumerator CaptureScreenshot(string path)
        {
            yield return new WaitForEndOfFrame();
            Camera captureCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (captureCamera == null)
                throw new InvalidOperationException("캡처할 카메라를 찾지 못했습니다.");

            const int width = 1280;
            const int height = 720;
            RenderTexture renderTexture = RenderTexture.GetTemporary(width, height, 24);
            Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = captureCamera.targetTexture;
            try
            {
                captureCamera.targetTexture = renderTexture;
                captureCamera.Render();
                RenderTexture.active = renderTexture;
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                captureCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                Destroy(image);
                RenderTexture.ReleaseTemporary(renderTexture);
            }
            yield return null;
        }

        // 대소문자를 구분하지 않고 명령줄 플래그 존재 여부를 확인합니다.
        private static bool ContainsArgument(string[] arguments, string expected)
        {
            if (arguments == null)
                return false;
            for (int i = 0; i < arguments.Length; i++)
            {
                if (string.Equals(arguments[i], expected, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // 키 다음에 오는 명령줄 값을 읽고 없으면 기본값을 반환합니다.
        private static string ReadArgumentValue(string[] arguments, string key, string fallback)
        {
            if (arguments == null)
                return fallback;
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], key, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(arguments[i + 1]))
                {
                    return arguments[i + 1];
                }
            }
            return fallback;
        }

        // 실패 사유를 오류 로그로 남기고 Player를 실패 코드로 종료합니다.
        private static void FailAndQuit(string message)
        {
            Debug.LogError("[M2-SMOKE] FAIL " + message);
            Application.Quit(2);
        }
    }
}

using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class M1PlayerSmokeRunner : MonoBehaviour
    {
        private const string SmokeArgument = "-m1Smoke";
        private const string ScreenshotDirectoryArgument = "-m1ScreenshotDirectory";

        // 명령줄에 검증 인자가 있을 때만 자동 Player 시나리오를 시작합니다.
        private IEnumerator Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (!ContainsArgument(arguments, SmokeArgument))
                yield break;

            string screenshotDirectory = ReadArgumentValue(
                arguments,
                ScreenshotDirectoryArgument,
                Path.Combine(Application.persistentDataPath, "M1Smoke"));
            Directory.CreateDirectory(screenshotDirectory);
            yield return RunSmokeScenario(screenshotDirectory);
        }

        // 회색 상자 정상·경보 상태를 캡처하고 핵심 임무 상태를 끝까지 검증합니다.
        private IEnumerator RunSmokeScenario(string screenshotDirectory)
        {
            yield return null;
            yield return null;

            GameFlowController flow = FindAnyObjectByType<GameFlowController>();
            MissionDirector director = FindAnyObjectByType<MissionDirector>();
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            if (flow == null || director == null || player == null)
            {
                FailAndQuit("필수 M1 장면 구성요소를 찾지 못했습니다.");
                yield break;
            }

            flow.StartMissionImmediately();
            yield return CaptureScreenshot(Path.Combine(screenshotDirectory, "M1_Normal.png"));

            RelayGimmick[] relays = FindObjectsByType<RelayGimmick>();
            if (relays.Length != 2 || !relays[0].CompleteActivation() || !relays[1].CompleteActivation())
            {
                FailAndQuit("중계기 두 개를 활성화하지 못했습니다.");
                yield break;
            }

            VaultCoreObjective core = FindAnyObjectByType<VaultCoreObjective>();
            if (core == null || !core.Acquire() || director.Phase != MissionPhase.AlarmEscape)
            {
                FailAndQuit("코어 회수 또는 경보 전환에 실패했습니다.");
                yield break;
            }

            yield return new WaitForSeconds(0.4f);
            yield return CaptureScreenshot(Path.Combine(screenshotDirectory, "M1_Alarm.png"));

            ExtractionZone extraction = FindAnyObjectByType<ExtractionZone>();
            bool completed = extraction != null &&
                             extraction.TryExtract(player.gameObject) &&
                             director.ResolveFinalChoice(MissionFinalChoice.ReleaseNora) &&
                             director.Phase == MissionPhase.Completed;
            if (!completed)
            {
                FailAndQuit("추출 또는 최종 선택 완료에 실패했습니다.");
                yield break;
            }

            Debug.Log("[M1-SMOKE] PASS phase=" + director.Phase + " choice=" + director.FinalChoice);
            yield return new WaitForSeconds(0.25f);
            Application.Quit(0);
        }

        // 활성 카메라를 오프스크린 텍스처에 렌더링해 창 표시 여부와 무관하게 PNG를 저장합니다.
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
                UnityEngine.Object.Destroy(image);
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
                    return arguments[i + 1];
            }
            return fallback;
        }

        // 실패 사유를 오류 로그로 남기고 Player를 실패 코드로 종료합니다.
        private static void FailAndQuit(string message)
        {
            Debug.LogError("[M1-SMOKE] FAIL " + message);
            Application.Quit(2);
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public static class M2PlayerBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/M2_EchoVault.unity";
        private const string OutputDirectory = "E:/CodexValidation/CodexRemix1_M2_Player";
        private const string OutputPath = OutputDirectory + "/CodexRemix1_M2.exe";

        // 메뉴에서 M2 Baked Stage Windows Development Player를 생성합니다.
        [MenuItem("Tools/Echo Vault/M2 Windows Player 빌드")]
        public static void BuildFromMenu()
        {
            Build();
        }

        // Batchmode 검증에서 M2 Baked Stage Windows Development Player를 생성합니다.
        public static void BuildFromBatch()
        {
            Build();
        }

        // M2 대표 Scene 하나를 포함하는 Windows64 Development Player를 빌드하고 결과를 검증합니다.
        public static void Build()
        {
            Directory.CreateDirectory(OutputDirectory);
            BuildTarget buildTarget = BuildTarget.StandaloneWindows64;
            ScriptingImplementation previousBackend =
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            try
            {
                PlayerSettings.SetScriptingBackend(
                    NamedBuildTarget.Standalone,
                    ScriptingImplementation.Mono2x);
                if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                    throw new System.InvalidOperationException("M2 verification Player requires the Mono scripting backend.");
                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = OutputPath,
                    target = buildTarget,
                    options = BuildOptions.Development
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                {
                    throw new System.InvalidOperationException(
                        "M2 Player build failed: " + report.summary.result +
                        " errors=" + report.summary.totalErrors);
                }
                Debug.Log(
                    "[M2-BUILD] PASS path=" + OutputPath +
                    " bytes=" + report.summary.totalSize +
                    " backend=Mono" +
                    " graphics=ProjectDefault" +
                    " warnings=" + report.summary.totalWarnings);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, previousBackend);
            }
        }
    }
}

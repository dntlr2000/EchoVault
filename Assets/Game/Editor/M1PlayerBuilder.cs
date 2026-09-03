using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public static class M1PlayerBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/M1_Graybox.unity";
        private const string OutputDirectory = "E:/CodexValidation/CodexRemix1_M1_Player";
        private const string OutputPath = OutputDirectory + "/CodexRemix1_M1.exe";

        // 메뉴에서 검증용 Windows Development Player를 생성합니다.
        [MenuItem("Tools/Echo Vault/M1 Windows Player 빌드")]
        public static void BuildFromMenu()
        {
            Build();
        }

        // Batchmode 검증에서 Windows Development Player를 생성합니다.
        public static void BuildFromBatch()
        {
            Build();
        }

        // M1 장면 하나를 포함하는 Windows64 Development Player를 빌드하고 결과를 검증합니다.
        public static void Build()
        {
            Directory.CreateDirectory(OutputDirectory);
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Standalone,
                ScriptingImplementation.Mono2x);
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new System.InvalidOperationException("M1 verification Player requires the Mono scripting backend.");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException(
                    "M1 Player build failed: " + report.summary.result +
                    " errors=" + report.summary.totalErrors);

            Debug.Log(
                "[M1-BUILD] PASS path=" + OutputPath +
                " bytes=" + report.summary.totalSize +
                " backend=Mono" +
                " warnings=" + report.summary.totalWarnings);
        }
    }
}

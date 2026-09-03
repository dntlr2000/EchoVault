using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CodexRemix1.Game.Editor
{
    public static class M6CandidateBuilder
    {
        [Serializable]
        private sealed class CandidateBuildSummary
        {
            public string evidenceKind = "CLEAN_NON_INSTRUMENTED_BUILD_ONLY";
            public string unityVersion;
            public string scriptingBackend = "Mono";
            public string buildOptions = "None";
            public string scene = "Assets/Game/Scenes/M2_EchoVault.unity";
            public string result;
            public string executable;
            public ulong bytes;
            public int errors;
            public int warnings;
            public string[] managedAssemblies;
        }

        // 하네스가 없는 깨끗한 외부 사본에서 대표 임무만 포함하는 비개발 Mono 후보를 빌드합니다.
        public static void Build()
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output = Environment.GetEnvironmentVariable("ECHO_VAULT_CANDIDATE_ROOT");
            if (string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("ECHO_VAULT_CANDIDATE_ROOT is required.");
            output = Path.GetFullPath(output);
            if (!project.StartsWith("E:\\CodexValidation\\", StringComparison.OrdinalIgnoreCase) ||
                !output.StartsWith("E:\\CodexValidation\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Candidate project and output must stay under E:\\CodexValidation.");
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new InvalidOperationException("Preserve the previous candidate output; choose a new run directory.");
            if (Directory.EnumerateFiles("Assets", "*.asmdef", SearchOption.AllDirectories)
                .Any(path => File.ReadAllText(path).Contains("UnityPlayerVerification")))
                throw new InvalidOperationException("An instrumented verification bundle must not be included in the release candidate.");
            Directory.CreateDirectory(output);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            string executable = Path.Combine(output, "EchoVault.exe");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Game/Scenes/M2_EchoVault.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = executable,
                options = BuildOptions.None
            });
            string managed = Path.Combine(output, "EchoVault_Data", "Managed");
            string[] assemblies = Directory.Exists(managed)
                ? Directory.GetFiles(managed, "*.dll").Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
            var summary = new CandidateBuildSummary
            {
                unityVersion = Application.unityVersion, result = report.summary.result.ToString(),
                executable = executable, bytes = report.summary.totalSize,
                errors = report.summary.totalErrors, warnings = report.summary.totalWarnings,
                managedAssemblies = assemblies
            };
            File.WriteAllText(Path.Combine(output, "M6_CANDIDATE_BUILD.json"), JsonUtility.ToJson(summary, true));
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0 ||
                !File.Exists(executable) || !assemblies.Contains("CodexRemix1.Game.Runtime.dll"))
                throw new InvalidOperationException("Clean M6 candidate build failed or is incomplete.");
            if (assemblies.Any(name => name.Contains(".Tests") || name.Contains("TestRunner") || name.Contains("PlayModeTests") ||
                name.Contains("EditModeTests") || name.Contains("PlayerVerification") || name.StartsWith("UnityEditor", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("nunit", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A test or verification assembly leaked into the release candidate.");
            Debug.Log("[M6-CANDIDATE] Clean Mono BuildOptions.None succeeded; errors=" + summary.errors +
                ", warnings=" + summary.warnings + ", output=" + output);
        }
    }
}

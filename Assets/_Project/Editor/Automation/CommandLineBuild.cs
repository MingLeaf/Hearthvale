using System;
using System.IO;
using System.Linq;
using Hearthvale.Editor.Navigation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hearthvale.Editor.Automation
{
    public static class CommandLineBuild
    {
        private const string BuildPathArgument = "-hearthvaleBuildPath";

        [MenuItem("Tools/Hearthvale/Automation/Build Windows Development")]
        public static void BuildWindowsDevelopment()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName
                ?? throw new InvalidOperationException("Unable to resolve the project root.");
            string outputPath = ReadArgument(BuildPathArgument)
                ?? Path.Combine(projectRoot, "Builds", "Windows", "Hearthvale.exe");

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (!VillageNavMeshBaker.TryValidateLocalForBuild(out var navMeshError))
            {
                throw new BuildFailedException("Local NavMesh validation failed before Windows build: " + navMeshError);
            }

            if (!VillageNavigationValidator.TryValidate(out _, out var navigationSummary))
            {
                throw new BuildFailedException("Village navigation validation failed before Windows build: " + navigationSummary);
            }

            if (scenes.Length == 0)
            {
                throw new BuildFailedException("No enabled scenes are configured in Build Settings.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)
                ?? throw new InvalidOperationException("Build output path has no parent directory."));

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    "Windows build failed: " + summary.result + ", " + summary.totalErrors +
                    " error(s). Output: " + outputPath);
            }

            Debug.Log(
                "Windows development build succeeded: " + outputPath +
                " (" + summary.totalSize + " bytes, " + summary.totalTime + ").");
        }

        private static string ReadArgument(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int index = 0; index < arguments.Length - 1; index++)
            {
                if (string.Equals(arguments[index], name, StringComparison.Ordinal))
                {
                    return arguments[index + 1];
                }
            }

            return null;
        }
    }
}


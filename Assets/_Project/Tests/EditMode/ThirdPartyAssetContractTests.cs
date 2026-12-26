using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Hearthvale.Editor.VillageArt;
using NUnit.Framework;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class ThirdPartyAssetContractTests
    {
        private const string ThirdPartyRoot = "Assets/ThirdParty/Quaternius";
        private const long MaxApprovedSingleFileBytes = 100L * 1024L * 1024L;

        private static readonly string[] RequiredLicenses =
        {
            "Assets/ThirdParty/Quaternius/MedievalVillagePack/License.txt",
            "Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/License_Standard.txt",
            "Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/License_Standard.txt"
        };

        private static readonly string[] SourceArchives =
        {
            "Fantasy Props MegaKit[Standard].zip",
            "Medieval Village Pack.zip",
            "Stylized Nature MegaKit[Standard].zip",
            "Ultimate Animated Character Pack.zip"
        };

        [Test]
        public void ImportedSourceInventoryMatchesApprovedSelection()
        {
            var files = EnumerateImportedSourceFiles();
            var counts = files
                .GroupBy(path => Path.GetExtension(path).ToLowerInvariant())
                .ToDictionary(group => group.Key, group => group.Count());

            Assert.That(counts.GetValueOrDefault(".fbx"), Is.EqualTo(57), "Imported FBX count does not match the approved 57-file selection.");
            Assert.That(counts.GetValueOrDefault(".png"), Is.EqualTo(13), "Imported texture count does not match the approved 13-file selection.");
            Assert.That(counts.GetValueOrDefault(".txt"), Is.EqualTo(3), "Imported license count does not match the approved 3-file selection.");
            Assert.That(files.Length, Is.EqualTo(73), "Imported source inventory contains an unapproved or missing file.");
            Assert.That(files.Sum(FileLength), Is.EqualTo(27529020L), "Imported source byte count differs from the approved manifest.");
        }

        [Test]
        public void RequiredLicensesExistAndContainCc0Terms()
        {
            foreach (var assetPath in RequiredLicenses)
            {
                var fullPath = ToFullPath(assetPath);
                Assert.That(File.Exists(fullPath), Is.True, $"Missing third-party license: {assetPath}");
                var text = File.ReadAllText(fullPath);
                Assert.That(text, Does.Contain("CC0 1.0 Universal"), $"License does not identify CC0 1.0: {assetPath}");
                Assert.That(text, Does.Contain("Public Domain Dedication"), $"License is missing the public-domain dedication: {assetPath}");
            }
        }

        [Test]
        public void UnapprovedExportFormatsAndNonPlayerCharactersAreAbsent()
        {
            var disallowedExtensions = new[] { ".blend", ".obj", ".gltf", ".bin", ".mtl", ".orm" };
            var files = Directory.GetFiles(ToFullPath(ThirdPartyRoot), "*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var extension = Path.GetExtension(file).ToLowerInvariant();
                Assert.That(
                    disallowedExtensions.Contains(extension),
                    Is.False,
                    $"Unapproved third-party export is present: {ToAssetPath(file)}");
            }

            var playerRoot = ToFullPath("Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack");
            var playerFiles = Directory.GetFiles(playerRoot, "*", SearchOption.AllDirectories)
                .Where(path => new[] { ".fbx", ".txt" }.Contains(Path.GetExtension(path).ToLowerInvariant()))
                .Select(ToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.That(playerFiles, Is.EqualTo(new[]
            {
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/License.txt",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Casual2_Male.fbx",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Chef_Male.fbx",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/OldClassy_Female.fbx",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Viking_Male.fbx",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx",
                "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx"
            }), "Character import scope must contain only the approved Worker_Male/Worker_Female plus the four roster models and the shared license.");
            Assert.That(
                files.Any(path => path.IndexOf("Normals-UnrealEngine", StringComparison.OrdinalIgnoreCase) >= 0),
                Is.False,
                "Fantasy Unreal normal textures were imported but are explicitly out of scope.");
        }

        [Test]
        public void EveryImportedFileIsBelowSingleFileReviewLimit()
        {
            foreach (var file in EnumerateImportedSourceFiles())
            {
                Assert.That(
                    FileLength(file),
                    Is.LessThan(MaxApprovedSingleFileBytes),
                    $"Imported file exceeds the 100 MiB review limit: {ToAssetPath(file)}");
            }
        }

        [Test]
        public void OriginalArchivesRemainIgnoredAndUntracked()
        {
            var repositoryRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var archive in SourceArchives)
            {
                var relativePath = $"download/{archive}";
                Assert.That(File.Exists(Path.Combine(repositoryRoot, relativePath)), Is.True, $"Original archive is missing: {relativePath}");
                var ignoreResult = RunGit(repositoryRoot, $"check-ignore --quiet -- \"{relativePath}\"");
                Assert.That(ignoreResult.ExitCode, Is.EqualTo(0), $"Original archive is not ignored by Git: {relativePath}. Git output: {ignoreResult.Output}");
                var trackedResult = RunGit(repositoryRoot, $"ls-files --error-unmatch -- \"{relativePath}\"");
                Assert.That(trackedResult.ExitCode, Is.Not.EqualTo(0), $"Original archive is tracked by Git: {relativePath}. Git output: {trackedResult.Output}");
            }
        }

        private static string[] EnumerateImportedSourceFiles()
        {
            return VillageArtBuildManifest.ApprovedModelPaths
                .Concat(VillageArtBuildManifest.ApprovedTexturePaths)
                .Concat(RequiredLicenses)
                .Select(ToFullPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        private static long FileLength(string path) => new FileInfo(path).Length;

        private static string ToFullPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

        private static string ToAssetPath(string fullPath)
        {
            var normalized = fullPath.Replace('\\', '/');
            var assetsIndex = normalized.IndexOf("/Assets/", StringComparison.Ordinal);
            return assetsIndex >= 0 ? normalized.Substring(assetsIndex + 1) : normalized;
        }

        private static GitResult RunGit(string workingDirectory, string arguments)
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = $"-c safe.directory=\"{workingDirectory.Replace('\\', '/')}\" {arguments}",
                    WorkingDirectory = workingDirectory,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                process.Start();
                var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
                process.WaitForExit();
                return new GitResult(process.ExitCode, output.Trim());
            }
        }

        private readonly struct GitResult
        {
            public GitResult(int exitCode, string output)
            {
                ExitCode = exitCode;
                Output = output;
            }

            public int ExitCode { get; }
            public string Output { get; }
        }
    }
}





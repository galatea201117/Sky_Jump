using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SkyJump.Editor
{
    public static class SkyJumpBuild
    {
        [MenuItem("Sky Jump/Build Windows x64")]
        public static void Windows()
        {
            // 跟随 Build Settings 中勾选的场景，避免在脚本里维护另一份清单。
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            var report = BuildPipeline.BuildPlayer(
                scenes, "Builds/Windows/SkyJump.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("Sky Jump build: " + report.summary.result);
            }
        }
    }
}

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>
    /// 확인용 Windows 빌드. 프로젝트 설정(전체 화면 등)은 바꾸지 않고, 창 크기는 실행할 때 명령줄 인수로 정한다.
    /// 결과: 프로젝트/Diagnostics/Build/TteokBangatgan.exe (git 제외 폴더)
    /// 실행 예: TteokBangatgan.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540
    /// </summary>
    public static class WindowsTestBuild
    {
        [MenuItem("떡방앗간/확인용 Windows 빌드")]
        public static void Build() => Run();

        public static void BuildAndExit() => EditorApplication.Exit(Run() ? 0 : 1);

        static bool Run()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Diagnostics", "Build", "TteokBangatgan.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[WindowsTestBuild] {report.summary.result} → {output}");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
#endif

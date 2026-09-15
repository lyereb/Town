#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dragon.Editor
{
    /// <summary>
    /// WebGL 打包：写入 version.json，并将版本号 +0.01 写回 PlayerSettings。
    /// 手动改版本：Player Settings → Version。
    /// </summary>
    public class WebGLVersionJsonPostprocessor : IPostprocessBuildWithReport
    {
        private const string FileName = "version.json";
        private const decimal Step = 0.01m;
        private const string DefaultVersion = "0.01";

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL)
            {
                return;
            }

            string outputDir = report.summary.outputPath;
            if (string.IsNullOrEmpty(outputDir) || !Directory.Exists(outputDir))
            {
                Debug.LogError($"[WebGLVersion] 产物目录无效: {outputDir}");
                return;
            }

            string currentVersion = NormalizeVersion(PlayerSettings.bundleVersion);
            var payload = new VersionPayload
            {
                version = currentVersion,
                buildTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            };

            string json = JsonUtility.ToJson(payload, true);
            string path = Path.Combine(outputDir, FileName);
            File.WriteAllText(path, json);

            string nextVersion = FormatVersion(ParseVersion(currentVersion) + Step);
            PlayerSettings.bundleVersion = nextVersion;
            AssetDatabase.SaveAssets();

            Debug.Log($"[WebGLVersion] 已写入 {path}（本次={currentVersion}，下次={nextVersion}）\n{json}");
        }

        private static string NormalizeVersion(string versionText)
        {
            return FormatVersion(ParseVersion(versionText));
        }

        private static decimal ParseVersion(string versionText)
        {
            if (string.IsNullOrWhiteSpace(versionText))
            {
                return ParseVersion(DefaultVersion);
            }

            if (decimal.TryParse(
                    versionText.Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal value)
                && value >= 0m)
            {
                return Math.Round(value, 2, MidpointRounding.AwayFromZero);
            }

            Debug.LogWarning($"[WebGLVersion] 版本号无效「{versionText}」，回退到 {DefaultVersion}");
            return ParseVersion(DefaultVersion);
        }

        private static string FormatVersion(decimal value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        [Serializable]
        private class VersionPayload
        {
            public string version;
            public string buildTime;
        }
    }
}
#endif

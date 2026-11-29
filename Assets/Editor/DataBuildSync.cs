using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace DeadlineRush.Editor
{
    /// <summary>
    /// Tự động đồng bộ dữ liệu tường thuật từ Assets/_Project/Data sang Assets/Resources/Data
    /// trước khi BuildPlayer (để bản build mọi nền tảng đọc được qua Resources.Load) và dọn sạch sau build.
    /// </summary>
    public class DataBuildSync : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string SourceDataDir = "Assets/_Project/Data";
        private const string TargetResourcesDir = "Assets/Resources";
        private const string TargetResourcesDataDir = "Assets/Resources/Data";

        private static bool _createdResourcesRoot;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!Directory.Exists(SourceDataDir))
            {
                return;
            }

            _createdResourcesRoot = !Directory.Exists(TargetResourcesDir);
            CleanupSyncedData();

            CopyDataFiles(SourceDataDir, TargetResourcesDataDir);
            AssetDatabase.Refresh();
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            CleanupSyncedData();
            AssetDatabase.Refresh();
        }

        private static void CopyDataFiles(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                if (file.EndsWith(".meta"))
                {
                    continue;
                }

                string destFile = Path.Combine(targetDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(targetDir, Path.GetFileName(subDir));
                CopyDataFiles(subDir, destSubDir);
            }
        }

        private static void CleanupSyncedData()
        {
            if (Directory.Exists(TargetResourcesDataDir))
            {
                Directory.Delete(TargetResourcesDataDir, recursive: true);
            }

            string dataMeta = TargetResourcesDataDir + ".meta";
            if (File.Exists(dataMeta))
            {
                File.Delete(dataMeta);
            }

            if (_createdResourcesRoot && Directory.Exists(TargetResourcesDir)
                && Directory.GetFileSystemEntries(TargetResourcesDir).Length == 0)
            {
                Directory.Delete(TargetResourcesDir, recursive: false);
                string resMeta = TargetResourcesDir + ".meta";
                if (File.Exists(resMeta))
                {
                    File.Delete(resMeta);
                }
            }
        }
    }
}

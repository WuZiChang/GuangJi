using System;
using System.IO;

namespace WallpaperJournal.Services
{
    public static class AppStorage
    {
        private const string DataRootOverrideVariable = "GUANGJI_DATA_ROOT";

        public static string Library;
        public static string DataRoot { get { return string.IsNullOrEmpty(Library) ? DefaultRoot : Library; } }
        public static string Cache { get { return Path.Combine(DataRoot, "Thumbnails"); } }
        public static string DefaultRoot
        {
            get
            {
                string overrideRoot = Environment.GetEnvironmentVariable(DataRootOverrideVariable);
                if (!string.IsNullOrWhiteSpace(overrideRoot))
                {
                    return Path.GetFullPath(overrideRoot);
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GuangJiWallpaperJournal");
            }
        }

        public static string ImagesDirectory
        {
            get { return Path.Combine(DataRoot, "Images"); }
        }

        public static string RecordsFile
        {
            get { return Path.Combine(DataRoot, "records.json"); }
        }

        public static string RecordsBackupFile
        {
            get { return Path.Combine(DataRoot, "records.backup.json"); }
        }

        public static void EnsureCreated()
        {
            if (!string.IsNullOrEmpty(Library) && !File.Exists(RecordsFile))
                throw new IOException(L.T("找不到已配置的资料库，请检查磁盘连接"));
            Directory.CreateDirectory(DataRoot);
            Directory.CreateDirectory(ImagesDirectory);
        }
    }
}

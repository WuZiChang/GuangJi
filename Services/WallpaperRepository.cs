using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WallpaperJournal.Models;

namespace WallpaperJournal.Services
{
    public sealed class WallpaperRepository
    {
        private const uint SpiGetDeskWallpaper = 0x0073;
        private readonly BingSpotlightService bingSpotlightService;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(
            uint action,
            uint parameter,
            StringBuilder value,
            uint update);

        public WallpaperRepository()
        {
            bingSpotlightService = new BingSpotlightService();
        }

        public IList<WallpaperRecord> LoadAll()
        {
            EnsureStorage();

            if (!File.Exists(AppStorage.RecordsFile))
            {
                return new List<WallpaperRecord>();
            }

            try
            {
                return ReadRecords(AppStorage.RecordsFile);
            }
            catch
            {
                if (File.Exists(AppStorage.RecordsBackupFile))
                {
                    return ReadRecords(AppStorage.RecordsBackupFile);
                }

                throw;
            }
        }

        public CaptureResult CaptureCurrentWallpaper(bool enrich = true, int duplicate = 0)
        {
            EnsureStorage();

            string sourcePath = GetCurrentWallpaperPath();
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    L.T("没有找到当前桌面壁纸文件。请等待壁纸切换完成后再试。"),
                    sourcePath);
            }

            return ImportImage(sourcePath, duplicate, null, enrich);
        }

        public CaptureResult ImportImage(string sourcePath, int duplicate, WallpaperRecord metadata, bool enrich = false)
        {
            string sha256 = ComputeSha256(sourcePath);
            List<WallpaperRecord> records = new List<WallpaperRecord>(LoadAll());

            for (int index = 0; duplicate != 2 && index < records.Count; index++)
            {
                if (string.Equals(records[index].Sha256, sha256, StringComparison.OrdinalIgnoreCase))
                {
                    if (enrich && !records[index].Edited && !records[index].HasBilingual && duplicate == 0 && string.IsNullOrWhiteSpace(records[index].Story))
                    {
                        bingSpotlightService.TryEnrich(records[index]);
                        SaveAll(records);
                    }

                    return new CaptureResult(records[index], false);
                }
            }

            DateTime capturedAt = DateTime.Now;
            string id = Guid.NewGuid().ToString("N");
            string extension = GetSafeExtension(sourcePath);
            string targetName = string.Format(
                "{0}_{1}{2}",
                capturedAt.ToString("yyyyMMdd_HHmmss"),
                id.Substring(0, 8),
                extension);
            string targetPath = Path.Combine(AppStorage.ImagesDirectory, targetName);

            int width;
            int height;
            ReadDimensions(sourcePath, out width, out height);
            if (width <= 0 || height <= 0) throw new InvalidDataException(L.T("图片无法解码"));
            File.Copy(sourcePath, targetPath, false);

            WallpaperRecord record = new WallpaperRecord
            {
                Id = id,
                CapturedAt = capturedAt,
                ImagePath = targetPath,
                OriginalPath = sourcePath,
                FileName = targetName,
                Sha256 = sha256,
                Width = width,
                Height = height,
                FileSize = new FileInfo(targetPath).Length,
                Title = L.T("桌面壁纸 ") + capturedAt.ToString("MM.dd"),
                Location = string.Empty,
                Story = string.Empty,
                Copyright = string.Empty,
                SourceUrl = string.Empty,
                Note = string.Empty,
                IsFavorite = false
            };

            try
            {
                if (metadata != null)
                {
                    record.Title = metadata.Title;
                    record.SourceName = metadata.SourceName;
                    record.Story = metadata.Story;
                    record.Copyright = metadata.Copyright;
                    record.Location = metadata.Location;
                    record.SourceUrl = metadata.SourceUrl;
                    record.BingPhotoId = metadata.BingPhotoId;
                    if (!string.IsNullOrEmpty(metadata.SourceUrl)) record.OriginalPath = "";
                }
                if (enrich) bingSpotlightService.TryEnrich(record);
                records.Insert(0, record);
                SaveAll(records);
            }
            catch
            {
                TryDelete(targetPath);
                throw;
            }

            return new CaptureResult(record, true);
        }

        public bool EnrichRecordFromUrl(WallpaperRecord record, string sourceUrl)
        {
            if (record == null ||
                !bingSpotlightService.TryEnrichFromUrl(record, sourceUrl))
            {
                return false;
            }

            IList<WallpaperRecord> records = LoadAll();
            for (int index = 0; index < records.Count; index++)
            {
                if (string.Equals(records[index].Id, record.Id, StringComparison.Ordinal))
                {
                    records[index] = record;
                    break;
                }
            }

            SaveAll(records);
            return true;
        }

        // Called on the UI thread between foreground writes. Re-read instead of saving a stale snapshot.
        internal bool StorePair(WallpaperRecord source, BingStories pair)
        {
            var rows = ReadRecords(AppStorage.RecordsFile);
            var row = rows.FirstOrDefault(x => x.Id == source.Id);
            if (row == null || row.Sha256 != source.Sha256 || row.SourceUrl != source.SourceUrl ||
                row.Edited || row.Title != source.Title || row.Story != source.Story || !pair.Matches(row)) return false;
            // A second window may have finished the same lookup while this request was in flight.
            if (row.HasBilingual)
            {
                if (row.Bilingual.PhotoId != pair.PhotoId) return false;
                source.Bilingual = row.Bilingual;
                return true;
            }
            row.Bilingual = pair;
            SaveAll(rows);
            source.Bilingual = pair;
            return true;
        }

        public int DeleteRecords(IEnumerable<string> recordIds)
        {
            HashSet<string> ids = new HashSet<string>(
                recordIds ?? new string[0],
                StringComparer.Ordinal);

            if (ids.Count == 0)
            {
                return 0;
            }

            List<WallpaperRecord> records = new List<WallpaperRecord>(LoadAll());
            List<WallpaperRecord> remaining = new List<WallpaperRecord>();
            int deletedCount = 0;

            for (int index = 0; index < records.Count; index++)
            {
                WallpaperRecord record = records[index];
                if (record != null && ids.Contains(record.Id))
                {

                    deletedCount++;
                }
                else
                {
                    remaining.Add(record);
                }
            }

            if (deletedCount > 0)
            {
                SaveAll(remaining);
                foreach (var removed in records)
                {
                    if (removed == null || !ids.Contains(removed.Id)) continue;
                    TryDeleteOwnedImage(removed.ImagePath);
                    foreach (var photo in removed.VisitPhotos) TryDeleteOwnedImage(JournalArchive.PhotoPath(photo));
                }
            }

            return deletedCount;
        }

        public void SaveAll(IEnumerable<WallpaperRecord> records)
        {
            EnsureStorage();

            List<WallpaperRecord> snapshot = new List<WallpaperRecord>(records);
            string temporaryFile = AppStorage.RecordsFile + ".tmp";
            DataContractJsonSerializer serializer =
                new DataContractJsonSerializer(typeof(List<WallpaperRecord>));

            using (FileStream stream = File.Create(temporaryFile))
            {
                serializer.WriteObject(stream, snapshot);
            }

            if (File.Exists(AppStorage.RecordsFile))
            {
                File.Replace(temporaryFile, AppStorage.RecordsFile, AppStorage.RecordsBackupFile);
            }
            else File.Move(temporaryFile, AppStorage.RecordsFile);
        }

        public static string GetCurrentWallpaperPath()
        {
            object registryValue = Registry.GetValue(
                @"HKEY_CURRENT_USER\Control Panel\Desktop",
                "WallPaper",
                null);

            string path = registryValue as string;
            if (!string.IsNullOrWhiteSpace(path))
            {
                path = Environment.ExpandEnvironmentVariables(path);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            StringBuilder buffer = new StringBuilder(1024);
            if (SystemParametersInfo(SpiGetDeskWallpaper, (uint)buffer.Capacity, buffer, 0))
            {
                path = buffer.ToString();
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private static List<WallpaperRecord> ReadRecords(string path)
        {
            DataContractJsonSerializer serializer =
                new DataContractJsonSerializer(typeof(List<WallpaperRecord>));

            using (FileStream stream = File.OpenRead(path))
            {
                List<WallpaperRecord> records =
                    serializer.ReadObject(stream) as List<WallpaperRecord>;
                return records ?? new List<WallpaperRecord>();
            }
        }

        private static void EnsureStorage()
        {
            AppStorage.EnsureCreated();
        }

        internal static string ComputeSha256(string path)
        {
            using (SHA256 algorithm = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter
                    .ToString(algorithm.ComputeHash(stream))
                    .Replace("-", string.Empty);
            }
        }

        internal static string GetSafeExtension(string path)
        {
            string extension = Path.GetExtension(path);
            if (string.IsNullOrWhiteSpace(extension))
            {
                return ".jpg";
            }

            extension = extension.ToLowerInvariant();
            if (extension == ".jpg" ||
                extension == ".jpeg" ||
                extension == ".png" ||
                extension == ".bmp")
            {
                return extension;
            }

            return ".jpg";
        }

        private static void ReadDimensions(string path, out int width, out int height)
        {
            width = 0;
            height = 0;

            try
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    BitmapDecoder decoder = BitmapDecoder.Create(
                        stream,
                        BitmapCreateOptions.DelayCreation,
                        BitmapCacheOption.OnLoad);

                    if (decoder.Frames.Count > 0)
                    {
                        width = decoder.Frames[0].PixelWidth;
                        height = decoder.Frames[0].PixelHeight;
                    }
                }
            }
            catch
            {
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void TryDeleteOwnedImage(string imagePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(imagePath))
                {
                    return;
                }

                string imagesRoot = Path.GetFullPath(AppStorage.ImagesDirectory)
                    .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string fullImagePath = Path.GetFullPath(imagePath);

                if (!fullImagePath.StartsWith(imagesRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (File.Exists(fullImagePath))
                {
                    File.Delete(fullImagePath);
                }
            }
            catch
            {
            }
        }
    }

    public sealed class CaptureResult
    {
        public CaptureResult(WallpaperRecord record, bool wasCreated)
        {
            Record = record;
            WasCreated = wasCreated;
        }

        public WallpaperRecord Record { get; private set; }

        public bool WasCreated { get; private set; }
    }
}

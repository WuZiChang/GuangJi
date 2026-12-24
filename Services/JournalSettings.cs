using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.IO.Compression;
using System.Runtime.Serialization.Json;
using System.Web.Script.Serialization;
using WallpaperJournal.Models;

namespace WallpaperJournal.Services
{
    public sealed class JournalSettings
    {
        public string Language { get; set; }
        public bool Tray { get; set; }
        public bool Greeting { get; set; }
        public bool HideSpotlightNotice { get; set; }
        public bool Enrich { get; set; }
        public int Duplicate { get; set; }
        public string Shortcut { get; set; }
        public string Library { get; set; }

        public JournalSettings()
        {
            Greeting = Enrich = true;
            Shortcut = "Ctrl+Alt+W";
        }

        static string SettingsPath { get { return Path.Combine(AppStorage.DefaultRoot, "settings.json"); } }

        public static JournalSettings Load()
        {
            if (!File.Exists(SettingsPath)) return new JournalSettings();
            var value = new JavaScriptSerializer().Deserialize<JournalSettings>(File.ReadAllText(SettingsPath));
            if (value == null) throw new InvalidDataException(L.T("设置文件为空"));
            AppStorage.Library = value.Library;
            return value;
        }

        public void Save()
        {
            Directory.CreateDirectory(AppStorage.DefaultRoot);
            string temp = SettingsPath + ".tmp";
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(SettingsPath)) File.Replace(temp, SettingsPath, null);
            else File.Move(temp, SettingsPath);
        }
    }

    public static class JournalArchive
    {
        static DataContractJsonSerializer Serializer()
        {
            return new DataContractJsonSerializer(typeof(List<WallpaperRecord>));
        }

        public static string PhotoPath(string name)
        {
            if (name == null || !System.Text.RegularExpressions.Regex.IsMatch(name, @"\Atrip_[0-9a-f]{32}\.(jpg|jpeg|png|bmp)\z"))
                throw new InvalidDataException(L.T("实拍照片文件名无效"));
            return Path.Combine(AppStorage.ImagesDirectory, name);
        }

        public static string NewPhoto(string file)
        {
            return "trip_" + Guid.NewGuid().ToString("N") + WallpaperRepository.GetSafeExtension(file);
        }

        public static void Export(string path, WallpaperRepository repo)
        {
            var rows = repo.LoadAll().ToList();
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
                {
                    foreach (var row in rows)
                    {
                        var file = row.ImagePath;
                        row.FileName = Path.GetFileName(file);
                        row.ImagePath = "Images/" + row.FileName;
                        row.OriginalPath = "";
                        zip.CreateEntryFromFile(file, row.ImagePath, CompressionLevel.NoCompression);
                        foreach (string photo in row.VisitPhotos)
                            zip.CreateEntryFromFile(PhotoPath(photo), "Visits/" + photo, CompressionLevel.NoCompression);
                    }
                    using (var stream = zip.CreateEntry("records.json").Open())
                        Serializer().WriteObject(stream, rows);
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        // Only write generated filenames. Never use an archive path as a local destination.
        public static int Import(string path, WallpaperRepository repo)
        {
            var rows = repo.LoadAll().ToList();
            int originalCount = rows.Count;
            var known = new HashSet<string>(rows.Select(r => r.Id), StringComparer.OrdinalIgnoreCase);
            var added = new List<string>();
            try
            {
                using (var zip = ZipFile.OpenRead(path))
                {
                    var manifest = zip.GetEntry("records.json");
                    if (manifest == null || manifest.Length > 64000000) throw new InvalidDataException(L.T("备份清单无效"));
                    List<WallpaperRecord> incoming;
                    using (var input = manifest.Open()) incoming = (List<WallpaperRecord>)Serializer().ReadObject(input);
                    foreach (var row in incoming)
                    {
                        Guid id;
                        if (!Guid.TryParseExact(row.Id, "N", out id)) throw new InvalidDataException(L.T("记录编号无效"));
                        if (!known.Add(row.Id)) continue;
                        var entry = zip.GetEntry("Images/" + row.FileName);
                        if (entry == null || entry.Length > 536870912) throw new InvalidDataException(L.T("备份图片缺失或过大"));
                        row.FileName = Guid.NewGuid().ToString("N") + WallpaperRepository.GetSafeExtension(row.FileName);
                        row.ImagePath = Path.Combine(AppStorage.ImagesDirectory, row.FileName);
                        row.OriginalPath = "";
                        Uri url;
                        if (!Uri.TryCreate(row.SourceUrl, UriKind.Absolute, out url) ||
                            (url.Scheme != "https" && url.Scheme != "http")) row.SourceUrl = "";
                        using (var output = new FileStream(row.ImagePath, FileMode.CreateNew))
                        using (var input = entry.Open())
                        {
                            added.Add(row.ImagePath);
                            input.CopyTo(output);
                        }
                        Verify(row);
                        for (int i = 0; i < row.VisitPhotos.Length; i++)
                        {
                            string old = row.VisitPhotos[i];
                            PhotoPath(old);
                            var image = zip.GetEntry("Visits/" + old);
                            if (image == null || image.Length > 536870912) throw new InvalidDataException(L.T("实拍照片缺失或过大"));
                            string name = NewPhoto(old);
                            string pathToPhoto = PhotoPath(name);
                            using (var input = image.Open())
                            using (var output = new FileStream(pathToPhoto, FileMode.CreateNew))
                            {
                                added.Add(pathToPhoto);
                                input.CopyTo(output);
                            }
                            row.Trip.Photos[i] = name;
                        }
                        rows.Add(row);
                    }
                }
                if (added.Count > 0) repo.SaveAll(rows);
                return rows.Count - originalCount;
            }
            catch
            {
                foreach (string file in added) File.Delete(file);
                throw;
            }
        }

        static void Verify(WallpaperRecord row)
        {
            if (!string.Equals(WallpaperRepository.ComputeSha256(row.ImagePath), row.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(L.T("图片校验失败，请检查原图或备份"));
        }

        public static void CopyLibrary(string target, WallpaperRepository repo)
        {
            if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
                throw new IOException(L.T("目标文件夹已有内容，请选择空文件夹"));
            var rows = repo.LoadAll().ToList();
            string images = Path.Combine(target, "Images");
            Directory.CreateDirectory(images);
            foreach (var row in rows)
            {
                string dest = Path.Combine(images, Path.GetFileName(row.ImagePath));
                File.Copy(row.ImagePath, dest);
                row.ImagePath = dest;
                Verify(row);
                foreach (string photo in row.VisitPhotos)
                {
                    string source = PhotoPath(photo), copy = Path.Combine(images, photo);
                    File.Copy(source, copy);
                    if (WallpaperRepository.ComputeSha256(source) != WallpaperRepository.ComputeSha256(copy))
                        throw new InvalidDataException(L.T("实拍照片校验失败"));
                }
            }
            using (var output = new FileStream(Path.Combine(target, "records.json"), FileMode.CreateNew))
                Serializer().WriteObject(output, rows);
        }
    }
}

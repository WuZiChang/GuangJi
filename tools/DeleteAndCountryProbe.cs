using System;
using System.Collections.Generic;
using System.IO;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

internal static class DeleteAndCountryProbe
{
    private static void Main()
    {
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "GuangJiDeleteProbe_" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("GUANGJI_DATA_ROOT", testRoot);

        WallpaperRepository repository = new WallpaperRepository();
        Directory.CreateDirectory(AppStorage.ImagesDirectory);

        string firstImage = Path.Combine(AppStorage.ImagesDirectory, "japan.jpg");
        string secondImage = Path.Combine(AppStorage.ImagesDirectory, "indonesia.jpg");
        File.WriteAllBytes(firstImage, new byte[] { 1, 2, 3 });
        File.WriteAllBytes(secondImage, new byte[] { 4, 5, 6 });

        WallpaperRecord japan = new WallpaperRecord
        {
            Id = "japan",
            CapturedAt = DateTime.Now,
            ImagePath = firstImage,
            Title = "日本，京都，嵯峨野竹林"
        };
        WallpaperRecord indonesia = new WallpaperRecord
        {
            Id = "indonesia",
            CapturedAt = DateTime.Now.AddMinutes(-1),
            ImagePath = secondImage,
            Title = "印度尼西亚小巽他群岛努萨伯尼达岛"
        };

        repository.SaveAll(new[] { japan, indonesia });

        Console.WriteLine("JAPAN=" + CountryCatalog.DetectCountry(japan));
        Console.WriteLine("INDONESIA=" + CountryCatalog.DetectCountry(indonesia));

        int deleted = repository.DeleteRecords(new[] { "japan" });
        Console.WriteLine("DELETED=" + deleted);
        Console.WriteLine("IMAGE_EXISTS=" + File.Exists(firstImage));
        Console.WriteLine("REMAINING=" + repository.LoadAll().Count);

        Directory.Delete(testRoot, true);
    }
}

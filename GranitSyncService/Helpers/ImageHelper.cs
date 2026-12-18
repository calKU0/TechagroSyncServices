using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TechagroApiSync.Shared.DTOs;

namespace GranitSyncService.Helpers
{
    public static class ImageHelper
    {
        // Prefix for drawings that have the same file name as a different photo
        private const string DrawingPrefix = "rys_";

        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };

        // Additional images of the same product: 11011060.jpg, 11011060_02.jpg, 0986017990_1.jpg
        private static readonly Regex SuffixRegex = new Regex(@"_(\d+)$", RegexOptions.Compiled);

        // Groups files by base name (without the _N suffix), sorted: main image first, then by suffix number
        public static Dictionary<string, List<string>> BuildIndex(string directory)
        {
            var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            if (!Directory.Exists(directory))
            {
                Log.Warning("Images directory {Directory} not found.", directory);
                return index;
            }

            foreach (var path in Directory.EnumerateFiles(directory))
            {
                if (!ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                    continue;

                var key = GetBaseName(Path.GetFileName(path));
                if (!index.TryGetValue(key, out var files))
                {
                    files = new List<string>();
                    index[key] = files;
                }
                files.Add(path);
            }

            foreach (var key in index.Keys.ToList())
            {
                index[key] = index[key]
                    .OrderBy(GetSuffixNumber)
                    .ThenBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            Log.Information("Indexed {Count} images in {Directory}.", index.Values.Sum(v => v.Count), directory);
            return index;
        }

        // Image from the CSV goes first (it becomes the default one), then its other variants,
        // then images named after the SKU, then drawings that are not identical to an existing photo
        public static List<ImageDto> FindProductImages(string sku, string csvImageName, Dictionary<string, List<string>> imagesIndex, Dictionary<string, List<string>> drawingsIndex)
        {
            csvImageName = csvImageName?.Trim();

            var keys = new List<string>();
            if (!string.IsNullOrEmpty(csvImageName))
                keys.Add(GetBaseName(csvImageName));
            if (!keys.Contains(sku, StringComparer.OrdinalIgnoreCase))
                keys.Add(sku);

            var images = new List<ImageDto>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddImage(string name, string path)
            {
                if (usedNames.Add(name))
                    images.Add(new ImageDto { Name = name, Path = path });
            }

            foreach (var key in keys)
            {
                if (imagesIndex.TryGetValue(key, out var files))
                {
                    foreach (var path in files)
                        AddImage(Path.GetFileName(path), path);
                }
            }

            foreach (var key in keys)
            {
                if (!drawingsIndex.TryGetValue(key, out var drawings))
                    continue;

                foreach (var path in drawings)
                {
                    var fileName = Path.GetFileName(path);
                    var photoPath = FindByFileName(imagesIndex, fileName);

                    if (photoPath == null)
                        AddImage(fileName, path);
                    else if (!FilesAreEqual(photoPath, path))
                        AddImage(DrawingPrefix + fileName, path);
                }
            }

            if (!string.IsNullOrEmpty(csvImageName))
            {
                var main = images.FirstOrDefault(i => string.Equals(i.Name, csvImageName, StringComparison.OrdinalIgnoreCase));
                if (main != null)
                {
                    images.Remove(main);
                    images.Insert(0, main);
                }
            }

            return images;
        }

        private static string GetBaseName(string fileName)
        {
            return SuffixRegex.Replace(Path.GetFileNameWithoutExtension(fileName), string.Empty);
        }

        private static int GetSuffixNumber(string path)
        {
            var match = SuffixRegex.Match(Path.GetFileNameWithoutExtension(path));
            return match.Success && int.TryParse(match.Groups[1].Value, out var number) ? number : 0;
        }

        private static string FindByFileName(Dictionary<string, List<string>> index, string fileName)
        {
            return index.TryGetValue(GetBaseName(fileName), out var files)
                ? files.FirstOrDefault(p => string.Equals(Path.GetFileName(p), fileName, StringComparison.OrdinalIgnoreCase))
                : null;
        }

        private static bool FilesAreEqual(string firstPath, string secondPath)
        {
            try
            {
                if (new FileInfo(firstPath).Length != new FileInfo(secondPath).Length)
                    return false;

                return File.ReadAllBytes(firstPath).SequenceEqual(File.ReadAllBytes(secondPath));
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to compare images {First} and {Second}.", firstPath, secondPath);
                return false;
            }
        }
    }
}

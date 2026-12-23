using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace WinImeNext.Settings.Core
{
    public sealed class ClipboardMemoryEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public DateTimeOffset CapturedAt { get; set; }
        public bool IsPinned { get; set; }
    }

    public sealed class ClipboardMemoryPage
    {
        public ClipboardMemoryPage(
            IReadOnlyList<ClipboardMemoryEntry> entries,
            int totalCount,
            int overallCount,
            int pageIndex,
            int pageCount,
            int pageSize)
        {
            Entries = entries;
            TotalCount = totalCount;
            OverallCount = overallCount;
            PageIndex = pageIndex;
            PageCount = pageCount;
            PageSize = pageSize;
        }

        public IReadOnlyList<ClipboardMemoryEntry> Entries { get; }
        public int TotalCount { get; }
        public int OverallCount { get; }
        public int PageIndex { get; }
        public int PageCount { get; }
        public int PageSize { get; }
    }

    public sealed class ClipboardMemoryStore
    {
        private static readonly char[] VersionedFieldSeparator = { '\t' };
        private readonly string _settingsDirectory;
        private readonly bool _loadConfiguredLocation;

        public ClipboardMemoryStore(string? storageDirectory = null, string? settingsDirectory = null)
        {
            var defaultDirectory = storageDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WinImeNext");
            _settingsDirectory = settingsDirectory ?? defaultDirectory;
            _loadConfiguredLocation = storageDirectory == null;
            StorageDirectory = storageDirectory == null
                ? LoadConfiguredDirectory(_settingsDirectory)
                : defaultDirectory;
            MemoryPath = Path.Combine(StorageDirectory, "clipboard-memory.dat");
        }

        public string StorageDirectory { get; private set; }
        public string MemoryPath { get; private set; }

        public void SetStorageDirectory(string storageDirectory)
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
                throw new ArgumentException("保存位置不能为空。", nameof(storageDirectory));
            var oldPath = MemoryPath;
            var newDirectory = Path.GetFullPath(storageDirectory);
            var newPath = Path.Combine(newDirectory, "clipboard-memory.dat");
            Directory.CreateDirectory(newDirectory);
            if (File.Exists(oldPath) && !File.Exists(newPath))
                File.Copy(oldPath, newPath);

            Directory.CreateDirectory(_settingsDirectory);
            File.WriteAllText(
                Path.Combine(_settingsDirectory, "clipboard-memory-location.dat"),
                newDirectory,
                new UTF8Encoding(false));
            StorageDirectory = newDirectory;
            MemoryPath = newPath;
        }

        private static string LoadConfiguredDirectory(string defaultDirectory)
        {
            var settingsPath = Path.Combine(defaultDirectory, "clipboard-memory-location.dat");
            try
            {
                if (!File.Exists(settingsPath))
                    return defaultDirectory;
                var configured = File.ReadAllText(settingsPath, Encoding.UTF8).Trim();
                return string.IsNullOrWhiteSpace(configured)
                    ? defaultDirectory
                    : Path.GetFullPath(configured);
            }
            catch (IOException)
            {
                return defaultDirectory;
            }
        }

        public IReadOnlyList<ClipboardMemoryEntry> Load()
        {
            if (!File.Exists(MemoryPath))
                return Array.Empty<ClipboardMemoryEntry>();
            try
            {
                var entries = new List<ClipboardMemoryEntry>();
                foreach (var line in File.ReadAllLines(MemoryPath, Encoding.UTF8))
                {
                    if (line.StartsWith("v2\t", StringComparison.Ordinal))
                    {
                        var parts = line.Split(VersionedFieldSeparator, 5);
                        if (parts.Length != 5 ||
                            !DateTimeOffset.TryParse(parts[1], out var versionedCapturedAt))
                            continue;
                        var versionedText = TryDecodeText(parts[4].AsSpan());
                        if (versionedText == null)
                            continue;
                        entries.Add(new ClipboardMemoryEntry
                        {
                            Id = parts[2],
                            Text = versionedText,
                            CapturedAt = versionedCapturedAt,
                            IsPinned = parts[3] == "1"
                        });
                        continue;
                    }

                    var tab = line.IndexOf('\t');
                    if (tab <= 0 ||
                        !DateTimeOffset.TryParse(line.AsSpan(0, tab), out var capturedAt))
                        continue;
                    var remainder = line.Substring(tab + 1);
                    var secondTab = remainder.IndexOf('\t');
                    var id = secondTab > 0 ? remainder.Substring(0, secondTab) : Guid.NewGuid().ToString("N");
                    var encodedText = secondTab > 0 ? remainder.Substring(secondTab + 1) : remainder;
                    var text = TryDecodeText(encodedText.AsSpan());
                    if (text != null)
                    {
                        entries.Add(new ClipboardMemoryEntry
                        {
                            Id = id,
                            Text = text,
                            CapturedAt = capturedAt
                        });
                    }
                }
                return entries
                    .Where(entry => !string.IsNullOrWhiteSpace(entry.Text))
                    .ToList();
            }
            catch (IOException)
            {
                return Array.Empty<ClipboardMemoryEntry>();
            }
        }

        private static string? TryDecodeText(ReadOnlySpan<char> encoded)
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(encoded.ToString()));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public bool Capture(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;
            var normalized = text!.Trim();
            var entries = Load().ToList();
            var newest = entries.OrderByDescending(entry => entry.CapturedAt).FirstOrDefault();
            if (newest != null &&
                string.Equals(newest.Text, normalized, StringComparison.Ordinal))
                return false;
            entries.Insert(0, new ClipboardMemoryEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Text = normalized,
                CapturedAt = DateTimeOffset.Now
            });
            Save(entries);
            return true;
        }

        public ClipboardMemoryEntry Add(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("剪切板内容不能为空。", nameof(text));
            var entries = Load().ToList();
            var entry = new ClipboardMemoryEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Text = text.Trim(),
                CapturedAt = DateTimeOffset.Now
            };
            entries.Insert(0, entry);
            Save(entries);
            return entry;
        }

        public bool Update(string id, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("剪切板内容不能为空。", nameof(text));
            var entries = Load().ToList();
            var entry = entries.FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.Ordinal));
            if (entry == null)
                return false;
            entry.Text = text.Trim();
            entry.CapturedAt = DateTimeOffset.Now;
            Save(entries);
            return true;
        }

        public bool Remove(string id)
        {
            var entries = Load().ToList();
            var removed = entries.RemoveAll(item =>
                string.Equals(item.Id, id, StringComparison.Ordinal));
            if (removed == 0)
                return false;
            Save(entries);
            return true;
        }

        public bool TogglePinned(string id)
        {
            var entries = Load().ToList();
            var entry = entries.FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.Ordinal));
            if (entry == null)
                return false;
            entry.IsPinned = !entry.IsPinned;
            Save(entries);
            return true;
        }

        public ClipboardMemoryPage Query(string? search, int pageIndex, int pageSize)
        {
            if (pageSize <= 0)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

            var allEntries = Load();
            var terms = (search ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var matching = allEntries
                .Where(entry => terms.All(term =>
                    entry.Text.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(entry => entry.IsPinned)
                .ThenByDescending(entry => entry.CapturedAt)
                .ToList();
            var pageCount = Math.Max(1, (matching.Count + pageSize - 1) / pageSize);
            var safePageIndex = Math.Max(0, Math.Min(pageIndex, pageCount - 1));
            return new ClipboardMemoryPage(
                matching.Skip(safePageIndex * pageSize).Take(pageSize).ToList(),
                matching.Count,
                allEntries.Count,
                safePageIndex,
                pageCount,
                pageSize);
        }

        private void Save(IReadOnlyList<ClipboardMemoryEntry> entries)
        {
            Directory.CreateDirectory(StorageDirectory);
            var lines = entries.Select(entry =>
                $"v2\t{entry.CapturedAt:O}\t{entry.Id}\t{(entry.IsPinned ? "1" : "0")}\t" +
                Convert.ToBase64String(Encoding.UTF8.GetBytes(entry.Text)));
            File.WriteAllLines(MemoryPath, lines, new UTF8Encoding(false));
        }

        public void Clear()
        {
            if (File.Exists(MemoryPath))
                File.Delete(MemoryPath);
        }

        public static string ExportText(IReadOnlyList<ClipboardMemoryEntry> entries)
        {
            if (entries == null)
                ArgumentNullException.ThrowIfNull(entries);
            return string.Join(
                Environment.NewLine + Environment.NewLine,
                entries
                    .OrderByDescending(entry => entry.IsPinned)
                    .ThenByDescending(entry => entry.CapturedAt)
                    .Select((entry, index) =>
                    $"[{index + 1}]{(entry.IsPinned ? " [置顶]" : string.Empty)} " +
                    $"{entry.CapturedAt:yyyy-MM-dd HH:mm:ss}" +
                    Environment.NewLine + entry.Text));
        }
    }
}

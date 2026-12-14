using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using CalmNote.Models;

namespace CalmNote.Services
{
    public class StorageService
    {
        public string RootDir { get; private set; }
        public string TextNotesDir { get; private set; }
        public string VoiceNotesDir { get; private set; }
        public string RemindersFilePath { get; private set; }
        public string SettingsFilePath { get; private set; }

        public StorageService()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            RootDir = Path.Combine(localAppData, "CalmNote");
            TextNotesDir = Path.Combine(RootDir, "TextNotes");
            VoiceNotesDir = Path.Combine(RootDir, "VoiceNotes");
            RemindersFilePath = Path.Combine(RootDir, "reminders.json");
            SettingsFilePath = Path.Combine(RootDir, "settings.json");

            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            Directory.CreateDirectory(RootDir);
            Directory.CreateDirectory(TextNotesDir);
            Directory.CreateDirectory(VoiceNotesDir);

            // Seed helpful default subfolders only if none exist yet
            if (Directory.GetDirectories(TextNotesDir).Length == 0)
            {
                Directory.CreateDirectory(Path.Combine(TextNotesDir, "General"));
                Directory.CreateDirectory(Path.Combine(TextNotesDir, "Personal"));
                Directory.CreateDirectory(Path.Combine(TextNotesDir, "Work"));
            }

            if (Directory.GetDirectories(VoiceNotesDir).Length == 0)
            {
                Directory.CreateDirectory(Path.Combine(VoiceNotesDir, "General"));
                Directory.CreateDirectory(Path.Combine(VoiceNotesDir, "Ideas"));
                Directory.CreateDirectory(Path.Combine(VoiceNotesDir, "Meetings"));
            }
        }

        public static string SanitizeFileName(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            string cleaned = name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                cleaned = cleaned.Replace(c, '-');
            }
            cleaned = cleaned.Trim('.', ' ');
            return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
        }

        public static string DefaultDateTitle()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH-mm");
        }

        // --- Subfolders (Shared logic for TextNotes & VoiceNotes) ---

        public List<NoteFolder> GetFolders(bool isVoice)
        {
            string baseDir = isVoice ? VoiceNotesDir : TextNotesDir;
            string ext = isVoice ? "*.wav" : "*.txt";

            if (!Directory.Exists(baseDir))
                Directory.CreateDirectory(baseDir);

            var dirs = Directory.GetDirectories(baseDir)
                .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (dirs.Count == 0)
            {
                string def = Path.Combine(baseDir, "General");
                Directory.CreateDirectory(def);
                dirs.Add(def);
            }

            var result = new List<NoteFolder>();
            foreach (string d in dirs)
            {
                int count = 0;
                try { count = Directory.GetFiles(d, ext).Length; } catch { }
                result.Add(new NoteFolder(Path.GetFileName(d), d, count));
            }
            return result;
        }

        public int GetTotalItemCount(bool isVoice)
        {
            string baseDir = isVoice ? VoiceNotesDir : TextNotesDir;
            string ext = isVoice ? "*.wav" : "*.txt";
            try
            {
                return Directory.GetFiles(baseDir, ext, SearchOption.AllDirectories).Length;
            }
            catch
            {
                return 0;
            }
        }

        public NoteFolder CreateFolder(bool isVoice, string folderName)
        {
            string baseDir = isVoice ? VoiceNotesDir : TextNotesDir;
            string safe = SanitizeFileName(folderName, "New Folder");
            string path = Path.Combine(baseDir, safe);

            if (Directory.Exists(path))
                throw new InvalidOperationException("A folder named \"" + safe + "\" already exists.");

            Directory.CreateDirectory(path);
            return new NoteFolder(safe, path, 0);
        }

        public NoteFolder RenameFolder(bool isVoice, string oldName, string newName)
        {
            string baseDir = isVoice ? VoiceNotesDir : TextNotesDir;
            string safeNew = SanitizeFileName(newName, "");
            if (string.IsNullOrWhiteSpace(safeNew))
                throw new InvalidOperationException("Folder name cannot be empty.");

            string oldPath = Path.Combine(baseDir, oldName);
            string newPath = Path.Combine(baseDir, safeNew);

            if (!Directory.Exists(oldPath))
                throw new DirectoryNotFoundException("Original folder was not found.");

            if (string.Equals(oldName, safeNew, StringComparison.OrdinalIgnoreCase))
            {
                // Case-only rename on Windows needs a temporary hop
                if (!string.Equals(oldName, safeNew, StringComparison.Ordinal))
                {
                    string tempPath = Path.Combine(baseDir, "__tmp_" + Guid.NewGuid().ToString("N"));
                    Directory.Move(oldPath, tempPath);
                    Directory.Move(tempPath, newPath);
                }
            }
            else
            {
                if (Directory.Exists(newPath))
                    throw new InvalidOperationException("A folder named \"" + safeNew + "\" already exists.");

                Directory.Move(oldPath, newPath);
            }

            string ext = isVoice ? "*.wav" : "*.txt";
            int count = Directory.GetFiles(newPath, ext).Length;
            return new NoteFolder(safeNew, newPath, count);
        }

        public void DeleteFolder(bool isVoice, string folderName)
        {
            string baseDir = isVoice ? VoiceNotesDir : TextNotesDir;
            string path = Path.Combine(baseDir, folderName);
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }

        // --- Text Notes ---

        public List<TextNoteItem> GetTextNotes(string folderName)
        {
            string dir = Path.Combine(TextNotesDir, folderName);
            var list = new List<TextNoteItem>();
            if (!Directory.Exists(dir)) return list;

            foreach (string file in Directory.GetFiles(dir, "*.txt"))
            {
                var fi = new FileInfo(file);
                string preview = "";
                try
                {
                    using (var sr = new StreamReader(file, Encoding.UTF8))
                    {
                        char[] buf = new char[140];
                        int read = sr.Read(buf, 0, buf.Length);
                        preview = new string(buf, 0, read).Replace("\r", " ").Replace("\n", " ").Trim();
                    }
                }
                catch { }

                list.Add(new TextNoteItem
                {
                    Title = Path.GetFileNameWithoutExtension(file),
                    FilePath = file,
                    FolderName = folderName,
                    ModifiedAt = fi.LastWriteTime,
                    Preview = preview
                });
            }

            return list.OrderByDescending(n => n.ModifiedAt).ToList();
        }

        public string ReadTextNote(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;
            return File.ReadAllText(filePath, Encoding.UTF8);
        }

        public string SaveTextNote(string folderName, string title, string content, string existingFilePath = null)
        {
            string dir = Path.Combine(TextNotesDir, folderName);
            Directory.CreateDirectory(dir);

            string safeTitle = SanitizeFileName(title, DefaultDateTitle());
            string targetPath = Path.Combine(dir, safeTitle + ".txt");

            if (!string.IsNullOrEmpty(existingFilePath) && File.Exists(existingFilePath))
            {
                if (!string.Equals(existingFilePath, targetPath, StringComparison.OrdinalIgnoreCase))
                {
                    targetPath = GetUniquePath(dir, safeTitle, ".txt");
                    File.WriteAllText(targetPath, content ?? string.Empty, Encoding.UTF8);
                    try { File.Delete(existingFilePath); } catch { }
                    return targetPath;
                }
                File.WriteAllText(existingFilePath, content ?? string.Empty, Encoding.UTF8);
                return existingFilePath;
            }

            targetPath = GetUniquePath(dir, safeTitle, ".txt");
            File.WriteAllText(targetPath, content ?? string.Empty, Encoding.UTF8);
            return targetPath;
        }

        public void DeleteFile(string filePath)
        {
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                File.Delete(filePath);
        }

        public string RenameFile(string filePath, string newTitle)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found.", filePath);

            string dir = Path.GetDirectoryName(filePath);
            string ext = Path.GetExtension(filePath);
            string safe = SanitizeFileName(newTitle, DefaultDateTitle());
            string newPath = Path.Combine(dir, safe + ext);

            if (string.Equals(filePath, newPath, StringComparison.OrdinalIgnoreCase))
                return filePath;

            newPath = GetUniquePath(dir, safe, ext);
            File.Move(filePath, newPath);
            return newPath;
        }

        // --- Voice Notes ---

        public string GetUniqueVoiceFilePath(string folderName, string title)
        {
            string dir = Path.Combine(VoiceNotesDir, folderName);
            Directory.CreateDirectory(dir);
            string safe = SanitizeFileName(title, DefaultDateTitle());
            return GetUniquePath(dir, safe, ".wav");
        }

        public List<VoiceNoteItem> GetVoiceNotes(string folderName)
        {
            string dir = Path.Combine(VoiceNotesDir, folderName);
            var list = new List<VoiceNoteItem>();
            if (!Directory.Exists(dir)) return list;

            foreach (string file in Directory.GetFiles(dir, "*.wav"))
            {
                var fi = new FileInfo(file);
                list.Add(new VoiceNoteItem
                {
                    Title = Path.GetFileNameWithoutExtension(file),
                    FilePath = file,
                    FolderName = folderName,
                    CreatedAt = fi.CreationTime,
                    FileSizeBytes = fi.Length,
                    Duration = ReadWavDuration(file)
                });
            }

            return list.OrderByDescending(v => v.CreatedAt).ToList();
        }

        private static TimeSpan ReadWavDuration(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var br = new BinaryReader(fs))
                {
                    if (fs.Length < 44) return TimeSpan.Zero;
                    fs.Position = 28;
                    int byteRate = br.ReadInt32();
                    if (byteRate <= 0) return TimeSpan.Zero;
                    long dataBytes = fs.Length - 44;
                    return TimeSpan.FromSeconds((double)dataBytes / byteRate);
                }
            }
            catch
            {
                return TimeSpan.Zero;
            }
        }

        private static string GetUniquePath(string dir, string baseName, string ext)
        {
            string candidate = Path.Combine(dir, baseName + ext);
            int counter = 2;
            while (File.Exists(candidate))
            {
                candidate = Path.Combine(dir, baseName + " (" + counter + ")" + ext);
                counter++;
            }
            return candidate;
        }

        // --- JSON Persistence for Reminders & Settings ---

        public List<ReminderItem> LoadReminders()
        {
            try
            {
                if (!File.Exists(RemindersFilePath)) return new List<ReminderItem>();
                using (var fs = File.OpenRead(RemindersFilePath))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<ReminderItem>));
                    var obj = ser.ReadObject(fs) as List<ReminderItem>;
                    return obj ?? new List<ReminderItem>();
                }
            }
            catch
            {
                return new List<ReminderItem>();
            }
        }

        public void SaveReminders(List<ReminderItem> reminders)
        {
            try
            {
                using (var fs = File.Create(RemindersFilePath))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<ReminderItem>));
                    ser.WriteObject(fs, reminders ?? new List<ReminderItem>());
                }
            }
            catch { }
        }

        public AppSettings LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsFilePath)) return new AppSettings();
                using (var fs = File.OpenRead(SettingsFilePath))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppSettings));
                    var obj = ser.ReadObject(fs) as AppSettings;
                    return obj ?? new AppSettings();
                }
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void SaveSettings(AppSettings settings)
        {
            try
            {
                using (var fs = File.Create(SettingsFilePath))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppSettings));
                    ser.WriteObject(fs, settings ?? new AppSettings());
                }
            }
            catch { }
        }
    }
}

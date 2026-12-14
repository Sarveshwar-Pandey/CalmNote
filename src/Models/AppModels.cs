using System;
using System.Collections.Generic;

namespace CalmNote.Models
{
    public class NoteFolder
    {
        public string Name { get; set; }
        public string FullPath { get; set; }
        public int ItemCount { get; set; }

        public NoteFolder(string name, string fullPath, int itemCount = 0)
        {
            Name = name;
            FullPath = fullPath;
            ItemCount = itemCount;
        }
    }

    public class TextNoteItem
    {
        public string Title { get; set; }
        public string FilePath { get; set; }
        public string FolderName { get; set; }
        public DateTime ModifiedAt { get; set; }
        public string Preview { get; set; }
    }

    public class VoiceNoteItem
    {
        public string Title { get; set; }
        public string FilePath { get; set; }
        public string FolderName { get; set; }
        public DateTime CreatedAt { get; set; }
        public TimeSpan Duration { get; set; }
        public long FileSizeBytes { get; set; }

        public string DurationText
        {
            get
            {
                if (Duration.TotalHours >= 1)
                    return Duration.ToString(@"hh\:mm\:ss");
                return Duration.ToString(@"mm\:ss");
            }
        }

        public string SizeText
        {
            get
            {
                if (FileSizeBytes >= 1024 * 1024)
                    return string.Format("{0:0.0} MB", FileSizeBytes / (1024.0 * 1024.0));
                if (FileSizeBytes >= 1024)
                    return string.Format("{0:0} KB", FileSizeBytes / 1024.0);
                return FileSizeBytes + " B";
            }
        }
    }

    public class ReminderItem
    {
        public string Id { get; set; }
        public string Task { get; set; }
        public DateTime TriggerAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsTriggered { get; set; }
        public bool IsCompleted { get; set; }
        public bool PlaySound { get; set; }

        public ReminderItem()
        {
            Id = Guid.NewGuid().ToString("N");
            CreatedAt = DateTime.Now;
            PlaySound = true;
        }
    }

    public class AppSettings
    {
        public bool DarkMode { get; set; }
        public bool AlwaysOnTop { get; set; }
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }

        public AppSettings()
        {
            DarkMode = false;
            AlwaysOnTop = true;
            WindowWidth = 780;
            WindowHeight = 560;
            WindowLeft = double.NaN;
            WindowTop = double.NaN;
        }
    }
}

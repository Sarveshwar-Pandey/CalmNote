using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using CalmNote.Models;

namespace CalmNote.Services
{
    public class ReminderService
    {
        private readonly StorageService _storage;
        private readonly List<ReminderItem> _reminders;
        private readonly DispatcherTimer _timer;

        public event Action<ReminderItem> ReminderTriggered;
        public event Action RemindersChanged;

        public ReminderService(StorageService storage)
        {
            _storage = storage;
            _reminders = _storage.LoadReminders();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _timer.Tick += OnTick;
            _timer.Start();
        }

        public List<ReminderItem> GetActiveReminders()
        {
            return _reminders
                .Where(r => !r.IsCompleted)
                .OrderBy(r => r.TriggerAt)
                .ToList();
        }

        public List<ReminderItem> GetCompletedReminders()
        {
            return _reminders
                .Where(r => r.IsCompleted)
                .OrderByDescending(r => r.TriggerAt)
                .Take(20)
                .ToList();
        }

        public int ActiveCount
        {
            get { return _reminders.Count(r => !r.IsCompleted); }
        }

        public ReminderItem AddReminder(string task, DateTime triggerAt, bool playSound = true)
        {
            var item = new ReminderItem
            {
                Task = string.IsNullOrWhiteSpace(task) ? "Reminder" : task.Trim(),
                TriggerAt = triggerAt,
                PlaySound = playSound,
                IsTriggered = false,
                IsCompleted = false
            };

            _reminders.Add(item);
            SaveAndNotify();
            return item;
        }

        public void MarkCompleted(string id)
        {
            var r = _reminders.FirstOrDefault(x => x.Id == id);
            if (r != null)
            {
                r.IsCompleted = true;
                r.IsTriggered = true;
                SaveAndNotify();
            }
        }

        public void Snooze(string id, int minutes)
        {
            var r = _reminders.FirstOrDefault(x => x.Id == id);
            if (r != null)
            {
                r.TriggerAt = DateTime.Now.AddMinutes(minutes);
                r.IsTriggered = false;
                r.IsCompleted = false;
                SaveAndNotify();
            }
        }

        public void DeleteReminder(string id)
        {
            _reminders.RemoveAll(x => x.Id == id);
            SaveAndNotify();
        }

        public void ClearCompleted()
        {
            _reminders.RemoveAll(x => x.IsCompleted);
            SaveAndNotify();
        }

        private void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            var due = _reminders
                .Where(r => !r.IsCompleted && !r.IsTriggered && now >= r.TriggerAt)
                .ToList();

            if (due.Count == 0) return;

            foreach (var r in due)
            {
                r.IsTriggered = true;
            }
            SaveAndNotify();

            foreach (var r in due)
            {
                var handler = ReminderTriggered;
                if (handler != null) handler(r);
            }
        }

        private void SaveAndNotify()
        {
            _storage.SaveReminders(_reminders);
            var handler = RemindersChanged;
            if (handler != null) handler();
        }

        public void Stop()
        {
            _timer.Stop();
        }
    }
}

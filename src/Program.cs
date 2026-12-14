using System;
using System.Threading;
using System.Windows;
using CalmNote.Services;
using CalmNote.UI;

namespace CalmNote
{
    public static class Program
    {
        private const string SingleInstanceMutexName = "CalmNote_SingleInstance_Mutex_v1";
        private const string ShowEventName = "CalmNote_ShowExisting_Event_v1";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing running instance to pop up on top of the screen
                    try
                    {
                        using (var showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            showEvent.Set();
                        }
                    }
                    catch { }
                    return;
                }

                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown
                };

                var storage = new StorageService();
                var mainWindow = new MainWindow(storage);
                mainWindow.Closed += (s, e) => app.Shutdown();

                // Background listener to wake this instance if the user launches CalmNote.exe again
                var wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
                var wakeThread = new Thread(() =>
                {
                    while (true)
                    {
                        try
                        {
                            wakeEvent.WaitOne();
                            app.Dispatcher.BeginInvoke(new Action(() => mainWindow.ShowAndFocusPopup()));
                        }
                        catch
                        {
                            break;
                        }
                    }
                })
                {
                    IsBackground = true
                };
                wakeThread.Start();

                mainWindow.Show();
                app.Run();
            }
        }
    }
}

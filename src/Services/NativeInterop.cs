using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;

namespace CalmNote.Services
{
    public static class NativeInterop
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;
        public const uint VK_SPACE = 0x20;

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyWindows11RoundedCorners(IntPtr hwnd)
        {
            try
            {
                if (hwnd == IntPtr.Zero) return;
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
            catch
            {
                // Safely ignored on older Windows builds
            }
        }

        private static byte[] _chimeWavCache;

        /// <summary>
        /// Plays a gentle, soothing two-note harmonic chime synthesized in memory (zero external audio files needed).
        /// </summary>
        public static void PlayGentleChime()
        {
            try
            {
                if (_chimeWavCache == null)
                {
                    _chimeWavCache = BuildGentleChimeWav();
                }

                using (var ms = new MemoryStream(_chimeWavCache))
                using (var player = new SoundPlayer(ms))
                {
                    player.Play();
                }
            }
            catch
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }
        }

        private static byte[] BuildGentleChimeWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.15;
            int sampleCount = (int)(sampleRate * durationSeconds);
            byte[] pcm = new byte[sampleCount * 2];

            // Soft pleasant C5 -> E5 -> G5 triad bell chime
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sample = 0.0;

                // Note 1: C5 (523.25 Hz) starting at 0.0s
                double env1 = Math.Exp(-t * 4.5) * Math.Min(1.0, t / 0.012);
                sample += 0.32 * env1 * Math.Sin(2.0 * Math.PI * 523.25 * t);
                sample += 0.10 * env1 * Math.Sin(2.0 * Math.PI * 1046.50 * t);

                // Note 2: G5 (783.99 Hz) starting at 0.18s
                if (t >= 0.18)
                {
                    double t2 = t - 0.18;
                    double env2 = Math.Exp(-t2 * 3.8) * Math.Min(1.0, t2 / 0.015);
                    sample += 0.30 * env2 * Math.Sin(2.0 * Math.PI * 783.99 * t2);
                    sample += 0.08 * env2 * Math.Sin(2.0 * Math.PI * 1567.98 * t2);
                }

                if (sample > 0.95) sample = 0.95;
                if (sample < -0.95) sample = -0.95;

                short s = (short)(sample * 32767.0);
                pcm[i * 2] = (byte)(s & 0xFF);
                pcm[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
            }

            using (var ms = new MemoryStream(44 + pcm.Length))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + pcm.Length);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(pcm.Length);
                bw.Write(pcm);
                return ms.ToArray();
            }
        }
    }
}

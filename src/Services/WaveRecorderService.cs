using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace CalmNote.Services
{
    public class AudioInputDevice
    {
        public int DeviceId { get; set; }
        public string Name { get; set; }
        public override string ToString() { return Name; }
    }

    /// <summary>
    /// Ultra-lightweight native Windows waveIn (winmm.dll) audio recorder.
    /// Records 16-bit PCM 44.1kHz mono WAV with real pause/resume and live amplitude metering.
    /// Zero external dependencies.
    /// </summary>
    public class WaveRecorderService : IDisposable
    {
        private const int SampleRate = 44100;
        private const short BitsPerSample = 16;
        private const short Channels = 1;
        private const int BufferCount = 4;
        private const int BufferMilliseconds = 80;

        private const int CALLBACK_FUNCTION = 0x00030000;
        private const int WIM_DATA = 0x3C0;
        private const int MMSYSERR_NOERROR = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEFORMATEX
        {
            public short wFormatTag;
            public short nChannels;
            public int nSamplesPerSec;
            public int nAvgBytesPerSec;
            public short nBlockAlign;
            public short wBitsPerSample;
            public short cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEHDR
        {
            public IntPtr lpData;
            public int dwBufferLength;
            public int dwBytesRecorded;
            public IntPtr dwUser;
            public int dwFlags;
            public int dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WAVEINCAPSW
        {
            public ushort wMid;
            public ushort wPid;
            public uint vDriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szPname;
            public uint dwFormats;
            public ushort wChannels;
            public ushort wReserved1;
        }

        private delegate void WaveInProc(IntPtr hWaveIn, int uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);

        [DllImport("winmm.dll")]
        private static extern int waveInGetNumDevs();

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int waveInGetDevCapsW(int uDeviceID, out WAVEINCAPSW pwic, int cbwic);

        [DllImport("winmm.dll")]
        private static extern int waveInOpen(out IntPtr phwi, int uDeviceID, ref WAVEFORMATEX lpFormat, WaveInProc dwCallback, IntPtr dwInstance, int fdwOpen);

        [DllImport("winmm.dll")]
        private static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInStart(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInStop(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInReset(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInClose(IntPtr hwi);

        private readonly object _sync = new object();
        private IntPtr _hWaveIn = IntPtr.Zero;
        private WaveInProc _callbackDelegate;

        private byte[][] _buffers;
        private GCHandle[] _bufferHandles;
        private IntPtr[] _headerPtrs;
        private int _headerSize;

        private MemoryStream _pcmStream;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private volatile bool _isRecording;
        private volatile bool _isPaused;
        private volatile bool _isClosing;

        public bool IsRecording { get { return _isRecording; } }
        public bool IsPaused { get { return _isPaused; } }
        public bool HasRecordedAudio { get { lock (_sync) { return _pcmStream != null && _pcmStream.Length > 0; } } }
        public TimeSpan Elapsed { get { return _stopwatch.Elapsed; } }

        /// <summary>
        /// Fires with normalized audio level (0.0 to 1.0) on each audio buffer.
        /// </summary>
        public event Action<double> LevelChanged;

        public static List<AudioInputDevice> GetInputDevices()
        {
            var list = new List<AudioInputDevice>();
            int count = waveInGetNumDevs();
            for (int i = 0; i < count; i++)
            {
                WAVEINCAPSW caps;
                if (waveInGetDevCapsW(i, out caps, Marshal.SizeOf(typeof(WAVEINCAPSW))) == MMSYSERR_NOERROR)
                {
                    list.Add(new AudioInputDevice { DeviceId = i, Name = caps.szPname });
                }
            }
            if (list.Count == 0)
            {
                list.Add(new AudioInputDevice { DeviceId = -1, Name = "Default Microphone" });
            }
            return list;
        }

        public void Start(int deviceId = -1)
        {
            lock (_sync)
            {
                StopAndCleanupDevice();

                _pcmStream = new MemoryStream(SampleRate * 2 * 10);
                _stopwatch.Reset();
                _isClosing = false;
                _isPaused = false;

                var format = new WAVEFORMATEX
                {
                    wFormatTag = 1, // PCM
                    nChannels = Channels,
                    nSamplesPerSec = SampleRate,
                    wBitsPerSample = BitsPerSample,
                    nBlockAlign = (short)(Channels * (BitsPerSample / 8)),
                    nAvgBytesPerSec = SampleRate * Channels * (BitsPerSample / 8),
                    cbSize = 0
                };

                _callbackDelegate = OnWaveInCallback;
                int dev = deviceId < 0 ? -1 : deviceId; // -1 = WAVE_MAPPER
                int res = waveInOpen(out _hWaveIn, dev, ref format, _callbackDelegate, IntPtr.Zero, CALLBACK_FUNCTION);
                if (res != MMSYSERR_NOERROR)
                {
                    _hWaveIn = IntPtr.Zero;
                    throw new InvalidOperationException("Could not open microphone (WinMM error " + res + "). Please check your Windows microphone permissions.");
                }

                int bytesPerBuffer = (SampleRate * format.nBlockAlign * BufferMilliseconds) / 1000;
                _headerSize = Marshal.SizeOf(typeof(WAVEHDR));
                _buffers = new byte[BufferCount][];
                _bufferHandles = new GCHandle[BufferCount];
                _headerPtrs = new IntPtr[BufferCount];

                for (int i = 0; i < BufferCount; i++)
                {
                    _buffers[i] = new byte[bytesPerBuffer];
                    _bufferHandles[i] = GCHandle.Alloc(_buffers[i], GCHandleType.Pinned);

                    var hdr = new WAVEHDR
                    {
                        lpData = _bufferHandles[i].AddrOfPinnedObject(),
                        dwBufferLength = bytesPerBuffer,
                        dwUser = (IntPtr)i
                    };

                    IntPtr hdrPtr = Marshal.AllocHGlobal(_headerSize);
                    Marshal.StructureToPtr(hdr, hdrPtr, false);
                    _headerPtrs[i] = hdrPtr;

                    waveInPrepareHeader(_hWaveIn, hdrPtr, _headerSize);
                    waveInAddBuffer(_hWaveIn, hdrPtr, _headerSize);
                }

                int startRes = waveInStart(_hWaveIn);
                if (startRes != MMSYSERR_NOERROR)
                {
                    StopAndCleanupDevice();
                    throw new InvalidOperationException("Could not start audio capture (WinMM error " + startRes + ").");
                }

                _isRecording = true;
                _stopwatch.Start();
            }
        }

        public void Pause()
        {
            lock (_sync)
            {
                if (!_isRecording || _isPaused) return;
                _isPaused = true;
                _stopwatch.Stop();
            }
            RaiseLevel(0.0);
        }

        public void Resume()
        {
            lock (_sync)
            {
                if (!_isRecording || !_isPaused) return;
                _isPaused = false;
                _stopwatch.Start();
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                if (!_isRecording) return;
                _isRecording = false;
                _isPaused = false;
                _stopwatch.Stop();
                StopAndCleanupDevice();
            }
            RaiseLevel(0.0);
        }

        public void Discard()
        {
            lock (_sync)
            {
                _isRecording = false;
                _isPaused = false;
                _stopwatch.Reset();
                StopAndCleanupDevice();
                if (_pcmStream != null)
                {
                    _pcmStream.Dispose();
                    _pcmStream = null;
                }
            }
            RaiseLevel(0.0);
        }

        public void SaveToWav(string filePath)
        {
            byte[] pcmData;
            lock (_sync)
            {
                if (_isRecording)
                {
                    _isRecording = false;
                    _isPaused = false;
                    _stopwatch.Stop();
                    StopAndCleanupDevice();
                }

                if (_pcmStream == null || _pcmStream.Length == 0)
                    throw new InvalidOperationException("No audio has been recorded yet.");

                pcmData = _pcmStream.ToArray();
                _pcmStream.Dispose();
                _pcmStream = null;
                _stopwatch.Reset();
            }

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs))
            {
                int byteRate = SampleRate * Channels * (BitsPerSample / 8);
                short blockAlign = (short)(Channels * (BitsPerSample / 8));

                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + pcmData.Length);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write(Channels);
                bw.Write(SampleRate);
                bw.Write(byteRate);
                bw.Write(blockAlign);
                bw.Write(BitsPerSample);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(pcmData.Length);
                bw.Write(pcmData);
            }

            RaiseLevel(0.0);
        }

        private void OnWaveInCallback(IntPtr hWaveIn, int uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
        {
            if (uMsg != WIM_DATA || _isClosing) return;

            WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(dwParam1, typeof(WAVEHDR));
            int recorded = hdr.dwBytesRecorded;
            int idx = hdr.dwUser.ToInt32();

            if (recorded > 0 && idx >= 0 && _buffers != null && idx < _buffers.Length)
            {
                byte[] buf = _buffers[idx];

                if (!_isPaused && _isRecording)
                {
                    lock (_sync)
                    {
                        if (_pcmStream != null && _isRecording && !_isPaused)
                        {
                            _pcmStream.Write(buf, 0, recorded);
                        }
                    }

                    // Compute smooth RMS audio level for live meter
                    double sumSquares = 0;
                    int samples = recorded / 2;
                    for (int i = 0; i < recorded - 1; i += 2)
                    {
                        short sample = (short)(buf[i] | (buf[i + 1] << 8));
                        double norm = sample / 32768.0;
                        sumSquares += norm * norm;
                    }
                    double rms = samples > 0 ? Math.Sqrt(sumSquares / samples) : 0.0;
                    double level = Math.Min(1.0, rms * 3.8);
                    RaiseLevel(level);
                }
                else
                {
                    RaiseLevel(0.0);
                }
            }

            if (!_isClosing && _hWaveIn != IntPtr.Zero)
            {
                waveInAddBuffer(hWaveIn, dwParam1, _headerSize);
            }
        }

        private void RaiseLevel(double level)
        {
            var handler = LevelChanged;
            if (handler != null) handler(level);
        }

        private void StopAndCleanupDevice()
        {
            if (_hWaveIn == IntPtr.Zero) return;

            _isClosing = true;
            IntPtr handle = _hWaveIn;
            _hWaveIn = IntPtr.Zero;

            try { waveInStop(handle); } catch { }
            try { waveInReset(handle); } catch { }

            if (_headerPtrs != null)
            {
                for (int i = 0; i < _headerPtrs.Length; i++)
                {
                    if (_headerPtrs[i] != IntPtr.Zero)
                    {
                        try { waveInUnprepareHeader(handle, _headerPtrs[i], _headerSize); } catch { }
                        Marshal.FreeHGlobal(_headerPtrs[i]);
                        _headerPtrs[i] = IntPtr.Zero;
                    }
                }
                _headerPtrs = null;
            }

            if (_bufferHandles != null)
            {
                for (int i = 0; i < _bufferHandles.Length; i++)
                {
                    if (_bufferHandles[i].IsAllocated)
                        _bufferHandles[i].Free();
                }
                _bufferHandles = null;
            }

            _buffers = null;

            try { waveInClose(handle); } catch { }
        }

        public void Dispose()
        {
            Discard();
        }
    }
}

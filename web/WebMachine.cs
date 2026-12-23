using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;
using ZXMAK2.Dependency;
using ZXMAK2.Engine;
using ZXMAK2.Engine.Interfaces;
using ZXMAK2.Hardware.Circuits.Sound;
using ZXMAK2.Host.Interfaces;
using ZXMAK2.Resources;

namespace Kozynax.Web
{
    internal static partial class BrowserVideo
    {
        [JSImport("present", "main.js")]
        internal static partial void Present(
            [JSMarshalAs<JSType.MemoryView>] Span<byte> rgba,
            int width,
            int height,
            float ratio);

        [JSImport("queueAudio", "main.js")]
        internal static partial void QueueAudio(
            [JSMarshalAs<JSType.MemoryView>] Span<byte> samples);
    }

    internal sealed class WebMachine : IDisposable
    {
        private readonly WebKeyboard _keyboard = new WebKeyboard();
        private readonly WebJoystick _joystick;
        private readonly WebHost _host;
        private readonly MachinesConfig _machines = new MachinesConfig();
        private Spectrum _spectrum;
        private InputAggregator _input;
        private byte[] _rgba = Array.Empty<byte>();
        private byte[] _audio = Array.Empty<byte>();
        private bool _paused;

        public WebMachine()
        {
            _joystick = new WebJoystick(_keyboard);
            _host = new WebHost(_keyboard, new WebMouse(), _joystick);
        }

        public string MachineName { get; private set; }
        public bool Paused
        {
            get => _paused;
            set => _paused = value;
        }

        public bool ArrowsAsJoystick
        {
            get => _joystick.ArrowsAsJoystick;
            set => _joystick.ArrowsAsJoystick = value;
        }

        public async Task StartAsync()
        {
            var resolver = new ResolverSimple();
            resolver.RegisterInstance<IResolver>(resolver);
            resolver.RegisterInstance<IUserMessage>(new WebUserMessage());
            resolver.RegisterInstance<IUserQuery>(new WebUserQuery());
            resolver.RegisterType<IPsgChip, PsgChip>();
            Locator.Init(resolver);

            BrowserDialog.SetStatus("Downloading ROMs...");
            var roms = await new HttpClient().GetByteArrayAsync(PageUri("ROMS.PAK"));
            // Browser base directory is "/", and GetAppFolder() trims that to "".
            File.WriteAllBytes("ROMS.PAK", roms);

            _machines.Load();
            var names = _machines.GetNames().ToArray();
            if (names.Length == 0)
                throw new InvalidOperationException("No machines found.");
        }

        public string[] MachineNames()
            => _machines.GetNames().ToArray();

        public string DefaultMachineName()
        {
            var node = _machines.GetDefaultConfig();
            return node?.Attributes?["name"]?.InnerText ?? MachineNames().FirstOrDefault();
        }

        public void LoadMachine(string name)
        {
            var node = _machines.GetConfig(name);
            if (node == null)
                throw new ArgumentException("Unknown machine: " + name);

            DisposeMachine();
            _spectrum = new Spectrum();
            _spectrum.Init();
            _spectrum.BusManager.SampleRate = 44100;
            _spectrum.BusManager.LoadConfigXml(node);
            _spectrum.DebugReset();
            _spectrum.IsRunning = true;
            MachineName = name;

            var bus = _spectrum.BusManager;
            _input = new InputAggregator(
                _host,
                bus.FindDevices<IKeyboardDevice>().ToArray(),
                bus.FindDevices<IMouseDevice>().ToArray(),
                bus.FindDevices<IJoystickDevice>().ToArray());

            BrowserDialog.SetStatus(name);
            RunFrame();
        }

        public void Reset()
        {
            if (_spectrum == null)
                return;
            _spectrum.DebugReset();
            _spectrum.IsRunning = true;
            _paused = false;
            RunFrame();
        }

        public void SetKey(string code, bool pressed)
            => _keyboard.SetCode(code, pressed);

        public void ReleaseKeys()
            => _keyboard.Reset();

        public void SetPad(bool left, bool right, bool up, bool down, bool fire)
            => _joystick.SetPad(left, right, up, down, fire);

        public void OpenFile(string fileName, byte[] data)
        {
            if (_spectrum == null)
                return;
            try
            {
                using var stream = new MemoryStream(data);
                var load = _spectrum.BusManager.LoadManager;
                if (!load.CheckCanOpenFileStream(fileName, stream))
                {
                    BrowserDialog.SetStatus("Unrecognized file: " + fileName);
                    return;
                }
                stream.Position = 0;
                var opened = load.OpenFileStream(fileName, stream);
                BrowserDialog.SetStatus(string.IsNullOrEmpty(opened) ? "Could not open " + fileName : "Opened " + opened);
            }
            catch (Exception ex)
            {
                BrowserDialog.SetStatus(ex.Message);
            }
        }

        public void QuickBoot()
        {
            if (_spectrum == null)
                return;
            try
            {
                using var stream = ResourceImages.BootZip;
                var load = _spectrum.BusManager.LoadManager;
                if (!load.CheckCanOpenFileStream("boot.zip", stream))
                {
                    BrowserDialog.SetStatus("Cannot open quick snapshot boot.zip");
                    return;
                }
                stream.Position = 0;
                load.OpenFileStream("boot.zip", stream);
                BrowserDialog.SetStatus("Quick boot");
            }
            catch (Exception ex)
            {
                BrowserDialog.SetStatus(ex.Message);
            }
        }

        public bool ToggleTape()
        {
            var tape = _spectrum?.BusManager.FindDevice<ITapeDevice>();
            if (tape == null)
                return false;
            if (tape.IsPlay)
                tape.Stop();
            else
                tape.Play();
            return tape.IsPlay;
        }

        public bool TapePlaying
            => _spectrum?.BusManager.FindDevice<ITapeDevice>()?.IsPlay ?? false;

        public void RunFrame()
            => RunFrames(1);

        public void RunFrames(int count)
        {
            if (_spectrum == null || _paused || count <= 0)
                return;

            for (var i = 0; i < count; i++)
            {
                _input.Scan();
                _spectrum.ExecuteFrame();
                QueueSound();
                if (i == count - 1)
                    PresentVideo();
            }
        }

        private void PresentVideo()
        {
            var ula = _spectrum.BusManager.FindDevice<IUlaDevice>();
            var video = ula?.VideoData;
            if (video?.Buffer == null)
                return;

            var width = video.Size.Width;
            var height = video.Size.Height;
            var pixels = width * height;
            if (_rgba.Length != pixels * 4)
                _rgba = new byte[pixels * 4];
            var src = video.Buffer;
            for (var i = 0; i < pixels && i < src.Length; i++)
            {
                var pixel = src[i];
                var dst = i * 4;
                _rgba[dst] = (byte)((pixel >> 16) & 0xFF);
                _rgba[dst + 1] = (byte)((pixel >> 8) & 0xFF);
                _rgba[dst + 2] = (byte)(pixel & 0xFF);
                _rgba[dst + 3] = 255;
            }
            BrowserVideo.Present(_rgba, width, height, video.Ratio);
        }

        private void QueueSound()
        {
            var sound = _spectrum.BusManager.SoundFrame;
            if (sound == null)
                return;
            var buffer = sound.GetBuffer();
            if (_audio.Length != buffer.Length * 4)
                _audio = new byte[buffer.Length * 4];
            Buffer.BlockCopy(buffer, 0, _audio, 0, _audio.Length);
            BrowserVideo.QueueAudio(_audio);
        }

        public void Dispose()
        {
            DisposeMachine();
            _host.Dispose();
        }

        private void DisposeMachine()
        {
            _input?.Dispose();
            _input = null;
            if (_spectrum != null)
            {
                _spectrum.BusManager.Disconnect();
                _spectrum.Dispose();
                _spectrum = null;
            }
        }

        private static Uri PageUri(string relative)
            => new Uri(new Uri(Program.PageBase()), relative);
    }
}

using System;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Threading.Tasks;

[assembly: SupportedOSPlatform("browser")]

namespace Kozynax.Web
{
    public static partial class Program
    {
        private static WebMachine _machine;

        public static Task Main() => Task.CompletedTask;

        [JSImport("pageBase", "main.js")]
        internal static partial string PageBase();

        [JSExport]
        public static async Task Init()
        {
            _machine = new WebMachine();
            await _machine.StartAsync();
        }

        [JSExport]
        public static string[] GetMachines()
            => _machine.MachineNames();

        [JSExport]
        public static string GetDefaultMachine()
            => _machine.DefaultMachineName();

        [JSExport]
        public static void LoadMachine(string name)
            => _machine.LoadMachine(name);

        [JSExport]
        public static void RunFrame()
            => _machine.RunFrame();

        [JSExport]
        public static void RunFrames(int count)
            => _machine.RunFrames(count);

        [JSExport]
        public static void SetPaused(bool paused)
            => _machine.Paused = paused;

        [JSExport]
        public static bool IsPaused()
            => _machine.Paused;

        [JSExport]
        public static void Reset()
            => _machine.Reset();

        [JSExport]
        public static void SetKey(string code, bool pressed)
            => _machine.SetKey(code, pressed);

        [JSExport]
        public static void ReleaseKeys()
            => _machine.ReleaseKeys();

        [JSExport]
        public static void SetPad(bool left, bool right, bool up, bool down, bool fire)
            => _machine.SetPad(left, right, up, down, fire);

        [JSExport]
        public static void SetArrowsAsJoystick(bool enabled)
            => _machine.ArrowsAsJoystick = enabled;

        [JSExport]
        public static void OpenFile(string fileName, byte[] data)
            => _machine.OpenFile(fileName, data);

        [JSExport]
        public static void QuickBoot()
            => _machine.QuickBoot();

        [JSExport]
        public static bool ToggleTape()
            => _machine.ToggleTape();

        [JSExport]
        public static bool TapePlaying()
            => _machine.TapePlaying;
    }
}

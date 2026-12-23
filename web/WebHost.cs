using ZXMAK2.Host.Entities;
using ZXMAK2.Host.Interfaces;

namespace Kozynax.Web
{
    /// <summary>
    /// Minimal host so <see cref="ZXMAK2.Engine.InputAggregator"/> can scan input.
    /// Video and sound are taken from the machine after each frame.
    /// </summary>
    internal sealed class WebHost : IHostService
    {
        public WebHost(WebKeyboard keyboard, WebMouse mouse, WebJoystick joystick)
        {
            Keyboard = keyboard;
            Mouse = mouse;
            Joystick = joystick;
        }

        public IHostKeyboard Keyboard { get; }
        public IHostMouse Mouse { get; }
        public IHostJoystick Joystick { get; }
        public SyncSource SyncSource { get; set; }
        public int SampleRate => 44100;
        public bool IsCaptured => false;
        public IMediaRecorder MediaRecorder { get; set; }

        public bool CheckSyncSourceSupported(SyncSource value) => value == SyncSource.None;
        public void PushFrame(IFrameInfo infoFrame, IFrameVideo videoFrame, IFrameSound soundFrame) { }
        public void CancelPush() { }
        public void Capture() { }
        public void Uncapture() { }
        public void Dispose() { }
    }
}

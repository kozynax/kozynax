using System.Collections.Generic;
using ZXMAK2.Host.Entities;
using ZXMAK2.Host.Interfaces;

namespace Kozynax.Web
{
    internal sealed class WebJoystick : IHostJoystick
    {
        private readonly WebKeyboard _keyboard;
        private bool _left, _right, _up, _down, _fire;
        private bool _padLeft, _padRight, _padUp, _padDown, _padFire;

        public WebJoystick(WebKeyboard keyboard)
        {
            _keyboard = keyboard;
        }

        public bool ArrowsAsJoystick { get; set; }

        public IKeyboardState KeyboardState { get; set; }
        public bool IsKeyboardStateRequired => true;

        public void SetPad(bool left, bool right, bool up, bool down, bool fire)
        {
            _padLeft = left;
            _padRight = right;
            _padUp = up;
            _padDown = down;
            _padFire = fire;
        }

        public void CaptureHostDevice(string hostId) { }
        public void ReleaseHostDevice(string hostId) { }

        public void Scan()
        {
            var left = _padLeft || _keyboard.IsPressed(Key.NumPad4);
            var right = _padRight || _keyboard.IsPressed(Key.NumPad6);
            var up = _padUp || _keyboard.IsPressed(Key.NumPad8);
            var down = _padDown || _keyboard.IsPressed(Key.NumPad2);
            var fire = _padFire || _keyboard.IsPressed(Key.NumPad5) || _keyboard.IsPressed(Key.NumPad0);
            if (ArrowsAsJoystick)
            {
                left |= _keyboard.IsPressed(Key.LeftArrow);
                right |= _keyboard.IsPressed(Key.RightArrow);
                up |= _keyboard.IsPressed(Key.UpArrow);
                down |= _keyboard.IsPressed(Key.DownArrow);
            }
            _left = left;
            _right = right;
            _up = up;
            _down = down;
            _fire = fire;
        }

        public IJoystickState GetState(string hostId)
            => new State(_left, _right, _up, _down, _fire);

        public IEnumerable<IHostDeviceInfo> GetAvailableJoysticks()
            => new IHostDeviceInfo[0];

        public void Dispose() { }

        private sealed class State : IJoystickState
        {
            public State(bool left, bool right, bool up, bool down, bool fire)
            {
                IsLeft = left;
                IsRight = right;
                IsUp = up;
                IsDown = down;
                IsFire = fire;
            }

            public bool IsLeft { get; }
            public bool IsRight { get; }
            public bool IsUp { get; }
            public bool IsDown { get; }
            public bool IsFire { get; }
        }
    }
}

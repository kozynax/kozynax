using ZXMAK2.Host.Interfaces;

namespace Kozynax.Web
{
    internal sealed class WebMouse : IHostMouse, IMouseState
    {
        public IMouseState MouseState => this;
        public bool IsCaptured => false;
        public int X => 0;
        public int Y => 0;
        public int Buttons => 0;

        public void Scan() { }
        public void Capture() { }
        public void Uncapture() { }
        public void Dispose() { }
    }
}

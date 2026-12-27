using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PetCursor
{
    /// <summary>A small see-through window that floats above everything and shows one picture.
    /// It works in real pixels, never takes focus and (unless asked) lets every click pass through.</summary>
    sealed class Layer : IDisposable
    {
        const string ClassName = "PetCursorLayer";
        static readonly object gate = new object(); static bool registered;
        static readonly N.WndProc proc = Dispatch;            // kept in a field so it is never collected
        static readonly System.Collections.Generic.Dictionary<IntPtr, Layer> live = new System.Collections.Generic.Dictionary<IntPtr, Layer>();

        public delegate bool Handler(int msg, IntPtr w, IntPtr l, out IntPtr result);
        public Handler OnMessage;
        public IntPtr Hwnd { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int W { get; private set; }
        public int H { get; private set; }
        public bool Visible { get; private set; }
        public byte Alpha = 255;

        IntPtr dc, dib, old, bits; int capW, capH; RenderTargetBitmap rtb; readonly DrawingVisual visual = new DrawingVisual();

        public Layer(string name, bool clickThrough)
        {
            IntPtr inst = N.GetModuleHandle(null);
            lock (gate) if (!registered)
                {
                    N.WNDCLASS c = new N.WNDCLASS(); c.Size = Marshal.SizeOf(typeof(N.WNDCLASS)); c.Proc = Marshal.GetFunctionPointerForDelegate(proc); c.Instance = inst; c.Name = ClassName;
                    N.RegisterClassEx(ref c); registered = true;
                }
            Hwnd = N.CreateWindowEx(N.EX_LAYERED | N.EX_TOP | N.EX_TOOL | N.EX_NOACT | (clickThrough ? N.EX_THROUGH : 0), ClassName, name, N.WS_POPUP, 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero);
            if (Hwnd == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            lock (live) live[Hwnd] = this;
        }

        static IntPtr Dispatch(IntPtr h, int m, IntPtr w, IntPtr l)
        {
            Layer x; lock (live) live.TryGetValue(h, out x); IntPtr r;
            if (m == 0x21) return new IntPtr(3);              // WM_MOUSEACTIVATE: never steal focus
            if (m == 0x2E0) return IntPtr.Zero;               // WM_DPICHANGED: we size ourselves
            if (x != null && x.OnMessage != null && x.OnMessage(m, w, l, out r)) return r;
            return N.DefWindowProc(h, m, w, l);
        }

        /// <summary>Open the drawing surface; dispose the returned context when done, then call Present.</summary>
        public DrawingContext Open() { return visual.RenderOpen(); }

        /// <summary>Turn what was drawn into pixels and put it on screen at x,y.</summary>
        public void Present(int x, int y, int w, int h)
        {
            if (w < 1 || h < 1 || w > 4000 || h > 4000) return;
            if (dib == IntPtr.Zero || w > capW || h > capH || w * h * 3 < capW * capH) Allocate(w, h);
            rtb.Clear(); rtb.Render(visual); rtb.CopyPixels(new Int32Rect(0, 0, capW, capH), bits, capW * capH * 4, capW * 4);
            W = w; H = h; Push(x, y);
        }
        void Push(int x, int y)
        {
            X = x; Y = y; N.PT dst = new N.PT(x, y), src = new N.PT(0, 0); N.SZ sz = new N.SZ(W, H); N.BLEND b = Blend();
            N.UpdateLayeredWindow(Hwnd, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref b, 2);
        }
        N.BLEND Blend() { N.BLEND b = new N.BLEND(); b.Alpha = Alpha; b.Format = 1; return b; }

        /// <summary>Move without redrawing. This is nearly free, so it can happen on every mouse movement.</summary>
        public void Move(int x, int y)
        {
            if (x == X && y == Y) return; X = x; Y = y;
            N.SetWindowPos(Hwnd, IntPtr.Zero, x, y, 0, 0, N.SWP_NOSIZE | N.SWP_NOZORDER | N.SWP_NOACTIVATE | N.SWP_NOREDRAW | N.SWP_NOOWNERZORDER | N.SWP_NOSENDCHANGING);
        }
        public void Fade(byte a) { if (a == Alpha) return; Alpha = a; N.BLEND b = Blend(); N.UpdateLayeredWindow(Hwnd, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, ref b, 2); }

        public void Show(bool on)
        {
            if (on == Visible) return; Visible = on; N.ShowWindow(Hwnd, on ? 8 : 0); if (on) Raise();
        }
        /// <summary>Back on top of every other window. Others can cover us again later, so this is repeated.</summary>
        public void Raise() { N.SetWindowPos(Hwnd, N.TOPMOST, 0, 0, 0, 0, N.SWP_NOSIZE | N.SWP_NOMOVE | N.SWP_NOACTIVATE | N.SWP_NOOWNERZORDER | N.SWP_NOSENDCHANGING); }
        public void PutBelow(Layer other) { N.SetWindowPos(Hwnd, other.Hwnd, 0, 0, 0, 0, N.SWP_NOSIZE | N.SWP_NOMOVE | N.SWP_NOACTIVATE | N.SWP_NOOWNERZORDER | N.SWP_NOSENDCHANGING); }

        /// <summary>What is on screen right now, for the tests.</summary>
        public BitmapSource Copy()
        {
            if (rtb == null || W < 1) return null; CroppedBitmap c = new CroppedBitmap(rtb.Clone(), new Int32Rect(0, 0, W, H)); c.Freeze(); return c;
        }

        void Allocate(int w, int h)
        {
            FreeBits(); capW = w; capH = h; N.BMI bi = new N.BMI(); bi.Size = 40; bi.Width = w; bi.Height = -h; bi.Planes = 1; bi.Bits = 32;
            IntPtr screen = N.GetDC(IntPtr.Zero); dc = N.CreateCompatibleDC(screen); N.ReleaseDC(IntPtr.Zero, screen);
            dib = N.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0); if (dib == IntPtr.Zero) throw new OutOfMemoryException("CreateDIBSection");
            old = N.SelectObject(dc, dib); rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        }
        void FreeBits()
        {
            if (dc == IntPtr.Zero) return; N.SelectObject(dc, old); N.DeleteObject(dib); N.DeleteDC(dc); dc = dib = old = bits = IntPtr.Zero; rtb = null;
        }
        public void Dispose()
        {
            if (Hwnd == IntPtr.Zero) return; lock (live) live.Remove(Hwnd); N.DestroyWindow(Hwnd); Hwnd = IntPtr.Zero; FreeBits(); Visible = false;
        }
    }
}

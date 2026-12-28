using Microsoft.Xna.Framework;
using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace TileMaster.Helper
{
    /// <summary>What MonoGame doesn't offer for the window, asked to SDL, the library it makes the window with on every system.</summary>
    public static class SdlWindow
    {
        private const string Library = "SDL2";

        static SdlWindow()
        {
            // The file that comes with MonoGame has another name on each system
            NativeLibrary.SetDllImportResolver(typeof(SdlWindow).Assembly, Resolve);
        }

        /// <summary>The place of the display the window is on, among all the displays, and its size.</summary>
        public static Rectangle GetDisplayBounds(GameWindow window)
        {
            int display = Math.Max(0, SDL_GetWindowDisplayIndex(window.Handle));
            if (SDL_GetDisplayBounds(display, out var bounds) != 0) throw new InvalidOperationException("The size of the display is not known");
            return new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }

        public static void Minimize(GameWindow window) => SDL_MinimizeWindow(window.Handle);

        private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (name != Library) return IntPtr.Zero;

            string file = OperatingSystem.IsWindows() ? "SDL2.dll" : OperatingSystem.IsMacOS() ? "libSDL2.dylib" : "libSDL2-2.0.so.0";
            return NativeLibrary.Load(file, assembly, searchPath);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SdlRectangle
        {
            public int X, Y, Width, Height;
        }

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_GetWindowDisplayIndex(IntPtr window);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_GetDisplayBounds(int display, out SdlRectangle bounds);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern void SDL_MinimizeWindow(IntPtr window);
    }
}

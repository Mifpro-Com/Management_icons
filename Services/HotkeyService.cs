using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using DesktopIconManager.Interop;

namespace DesktopIconManager.Services;

/// <summary>
/// Registers a system-wide hotkey and raises <see cref="Pressed"/> when it is triggered.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0xD1C0;
    private HwndSource? _source;
    private bool _registered;

    public event Action? Pressed;

    /// <summary>
    /// Registers <paramref name="virtualKey"/> with the given modifiers (e.g. Ctrl+Alt+I).
    /// Returns <c>false</c> when the combination is already taken by another application.
    /// </summary>
    public bool Register(uint modifiers, uint virtualKey)
    {
        if (_source is null)
        {
            var parameters = new HwndSourceParameters("DesktopIconManagerHotkey")
            {
                // A hidden top-level window reliably receives WM_HOTKEY from the dispatcher.
                WindowStyle = unchecked((int)0x80000000), // WS_POPUP
                ExtendedWindowStyle = NativeMethods.WS_EX_TOOLWINDOW,
                Width = 1,
                Height = 1
            };

            _source = new HwndSource(parameters);
            _source.AddHook(WndProc);
        }

        Unregister();
        _registered = NativeMethods.RegisterHotKey(_source.Handle, HotkeyId, modifiers, virtualKey);
        Log($"Register hwnd={_source.Handle} mods={modifiers} vk={virtualKey} ok={_registered} err={Marshal.GetLastWin32Error()}");
        return _registered;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            Log("WM_HOTKEY received");
            Pressed?.Invoke();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void Unregister()
    {
        if (_registered && _source is not null)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, HotkeyId);
            _registered = false;
        }
    }

    public void Dispose()
    {
        Unregister();

        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
    }

    private static void Log(string message)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "DesktopIconManager-hotkey.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break the app.
        }
    }
}

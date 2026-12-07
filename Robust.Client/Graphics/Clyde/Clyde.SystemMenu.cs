using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using TerraFX.Interop.Windows;

namespace Robust.Client.Graphics.Clyde;

// Windows: entries of a window's system menu (title bar right click, Alt+Space), and files on the clipboard.
// The window thread owns the windows: menu and clipboard work is done there.
internal partial class Clyde
{
    private sealed class SystemMenuWindow
    {
        public nint OldProc;
        public Clyde Clyde = default!;
        public readonly Dictionary<uint, (string Text, Action Action)> Items = new();
    }

    // Command ids of our entries: below 0xF000 (the SC_ values), low 4 bits zero (Windows uses them)
    private const uint SystemMenuFirstId = 0x1000;
    private static uint _nextSystemMenuId = SystemMenuFirstId;
    private static readonly ConcurrentDictionary<nint, SystemMenuWindow> SystemMenuWindows = new();
    private readonly ConcurrentQueue<Action> _systemMenuPicks = new();

    private bool SystemMenuAdd(WindowReg reg, string text, Action onSelected)
    {
        if (!OperatingSystem.IsWindows() || _windowing?.WindowGetWin32Window(reg) is not { } hWnd || hWnd == 0)
            return false;

        var id = _nextSystemMenuId;
        _nextSystemMenuId += 0x10;
        _windowing.RunOnWindowThread(() => SystemMenuAddOnWindowThread(hWnd, id, text, onSelected));
        return true;
    }

    private unsafe void SystemMenuAddOnWindowThread(nint hWnd, uint id, string text, Action onSelected)
    {
        var window = SystemMenuWindows.GetOrAdd(hWnd, _ => new SystemMenuWindow { Clyde = this });
        lock (window)
        {
            if (window.OldProc == 0)
            {
                window.OldProc = Windows.SetWindowLongPtrW((HWND)hWnd, GWLP.GWLP_WNDPROC,
                    (nint)(delegate* unmanaged<HWND, uint, WPARAM, LPARAM, LRESULT>)&SystemMenuWndProc);
            }

            var menu = Windows.GetSystemMenu((HWND)hWnd, BOOL.FALSE);
            if (menu == HMENU.NULL)
                return;

            if (window.Items.Count == 0)
                Windows.AppendMenuW(menu, MF.MF_SEPARATOR, 0, null);
            fixed (char* p = text)
            {
                Windows.AppendMenuW(menu, MF.MF_STRING, id, p);
            }

            window.Items[id] = (text, onSelected);
        }
    }

    [UnmanagedCallersOnly]
    private static LRESULT SystemMenuWndProc(HWND hWnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        if (!SystemMenuWindows.TryGetValue(hWnd, out var window))
            return Windows.DefWindowProcW(hWnd, msg, wParam, lParam);

        if (msg == WM.WM_SYSCOMMAND)
        {
            var id = (uint)((nuint)wParam & 0xFFF0);
            (string, Action) item;
            bool found;
            lock (window)
            {
                found = window.Items.TryGetValue(id, out item);
            }

            if (found)
            {
                window.Clyde._systemMenuPicks.Enqueue(item.Item2);
                return 0;
            }
        }

        unsafe
        {
            return Windows.CallWindowProcW(
                (delegate* unmanaged<HWND, uint, WPARAM, LPARAM, LRESULT>)window.OldProc, hWnd, msg, wParam, lParam);
        }
    }

    private void RunSystemMenuPicks()
    {
        while (_systemMenuPicks.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                _sawmillWin.Error($"Error in a system menu entry: {e}");
            }
        }
    }

    private unsafe string[] SystemMenuItems(WindowReg reg)
    {
        if (!OperatingSystem.IsWindows() || _windowing?.WindowGetWin32Window(reg) is not { } hWnd || hWnd == 0)
            return Array.Empty<string>();

        var menu = Windows.GetSystemMenu((HWND)hWnd, BOOL.FALSE);
        var count = Windows.GetMenuItemCount(menu);
        var texts = new List<string>();
        var buffer = stackalloc char[256];
        for (var i = 0; i < count; i++)
        {
            var length = Windows.GetMenuStringW(menu, (uint)i, buffer, 256, MF.MF_BYPOSITION);
            texts.Add(new string(buffer, 0, Math.Max(length, 0)));
        }

        return texts.ToArray();
    }

    private bool SystemMenuSelect(WindowReg reg, string text)
    {
        if (!OperatingSystem.IsWindows() || _windowing?.WindowGetWin32Window(reg) is not { } hWnd || hWnd == 0)
            return false;
        if (!SystemMenuWindows.TryGetValue(hWnd, out var window))
            return false;

        uint? id = null;
        lock (window)
        {
            foreach (var (itemId, item) in window.Items)
            {
                if (item.Text == text)
                    id = itemId;
            }
        }

        // The menu's own message, as a pick with the mouse or keys sends it
        return id != null && Windows.PostMessageW((HWND)hWnd, WM.WM_SYSCOMMAND, id.Value, 0);
    }

    private bool ClipboardSetFiles(string[] paths, byte[]? png)
    {
        if (!OperatingSystem.IsWindows() || _mainWindow == null ||
            _windowing?.WindowGetWin32Window(_mainWindow) is not { } hWnd || hWnd == 0)
            return false;

        var full = new string[paths.Length];
        for (var i = 0; i < paths.Length; i++)
            full[i] = Path.GetFullPath(paths[i]);

        _windowing.RunOnWindowThread(() =>
        {
            if (!ClipboardSetFilesOnWindowThread(hWnd, full, png))
                _sawmillWin.Warning("Could not put the files on the clipboard");
        });
        return true;
    }

    /// <summary>CF_HDROP data: a DROPFILES header, then each path as UTF-16 with a zero, then one more zero</summary>
    internal static byte[] MakeDropFiles(string[] paths)
    {
        const int headerSize = 20;
        var chars = 1;
        foreach (var path in paths)
            chars += path.Length + 1;

        var data = new byte[headerSize + chars * 2];
        BitConverter.TryWriteBytes(data.AsSpan(0, 4), headerSize); // pFiles
        BitConverter.TryWriteBytes(data.AsSpan(16, 4), 1); // fWide
        var at = headerSize;
        foreach (var path in paths)
        {
            Encoding.Unicode.GetBytes(path, data.AsSpan(at));
            at += (path.Length + 1) * 2;
        }

        return data;
    }

    private static unsafe bool ClipboardSetFilesOnWindowThread(nint hWnd, string[] paths, byte[]? png)
    {
        if (!Windows.OpenClipboard((HWND)hWnd))
            return false;

        try
        {
            Windows.EmptyClipboard();
            var ok = SetClipboardBytes(CF.CF_HDROP, MakeDropFiles(paths));
            // Explorer's copy says "copy", not "move"
            fixed (char* name = "Preferred DropEffect")
            {
                ok &= SetClipboardBytes(Windows.RegisterClipboardFormatW(name), BitConverter.GetBytes(1));
            }

            if (png != null)
            {
                fixed (char* name = "PNG")
                {
                    ok &= SetClipboardBytes(Windows.RegisterClipboardFormatW(name), png);
                }
            }

            return ok;
        }
        finally
        {
            Windows.CloseClipboard();
        }
    }

    private static unsafe bool SetClipboardBytes(uint format, byte[] bytes)
    {
        var handle = Windows.GlobalAlloc(GMEM.GMEM_MOVEABLE, (nuint)bytes.Length);
        if (handle == HGLOBAL.NULL)
            return false;

        var target = Windows.GlobalLock(handle);
        if (target == null)
        {
            Windows.GlobalFree(handle);
            return false;
        }

        Marshal.Copy(bytes, 0, (nint)target, bytes.Length);
        Windows.GlobalUnlock(handle);
        // The clipboard owns the memory once this works
        if (Windows.SetClipboardData(format, (HANDLE)handle) != HANDLE.NULL)
            return true;

        Windows.GlobalFree(handle);
        return false;
    }
}

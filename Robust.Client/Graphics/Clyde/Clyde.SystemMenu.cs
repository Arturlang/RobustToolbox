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
        /// <summary>The OS's own entries, before ours; -1 until we add one</summary>
        public int BaseCount = -1;
    }

    // Command ids of our entries: below 0xF000 (the SC_ values), low 4 bits zero (Windows uses them).
    // AddSystemMenuItem counts up from 0x1000, SetSystemMenuItems from 0x8000 each time.
    private const uint SystemMenuFirstId = 0x1000;
    private const uint SystemMenuSetFirstId = 0x8000;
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

            if (window.BaseCount < 0)
                window.BaseCount = Windows.GetMenuItemCount(menu);
            if (window.Items.Count == 0)
                Windows.AppendMenuW(menu, MF.MF_SEPARATOR, 0, null);
            fixed (char* p = text)
            {
                Windows.AppendMenuW(menu, MF.MF_STRING, id, p);
            }

            window.Items[id] = (text, onSelected);
        }
    }

    private bool SystemMenuSet(WindowReg reg, IReadOnlyList<SystemMenuEntry> entries)
    {
        if (!OperatingSystem.IsWindows() || _windowing?.WindowGetWin32Window(reg) is not { } hWnd || hWnd == 0)
            return false;

        _windowing.RunOnWindowThread(() => SystemMenuSetOnWindowThread(hWnd, entries));
        return true;
    }

    private unsafe void SystemMenuSetOnWindowThread(nint hWnd, IReadOnlyList<SystemMenuEntry> entries)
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

            if (window.BaseCount < 0)
                window.BaseCount = Windows.GetMenuItemCount(menu);
            // DeleteMenu destroys a submenu too
            while (Windows.GetMenuItemCount(menu) > window.BaseCount)
                Windows.DeleteMenu(menu, (uint)window.BaseCount, MF.MF_BYPOSITION);
            window.Items.Clear();
            if (entries.Count == 0)
                return;

            Windows.AppendMenuW(menu, MF.MF_SEPARATOR, 0, null);
            var next = SystemMenuSetFirstId;
            AppendSystemMenuEntries(menu, entries, window, ref next);
        }
    }

    private static unsafe void AppendSystemMenuEntries(HMENU menu, IReadOnlyList<SystemMenuEntry> entries,
        SystemMenuWindow window, ref uint next)
    {
        foreach (var entry in entries)
        {
            var flags = entry.Disabled ? MF.MF_GRAYED : 0u;
            if (entry.Children is { Count: > 0 } children)
            {
                var sub = Windows.CreatePopupMenu();
                AppendSystemMenuEntries(sub, children, window, ref next);
                fixed (char* p = entry.Text)
                {
                    Windows.AppendMenuW(menu, MF.MF_POPUP | flags, (nuint)sub.Value, p);
                }
            }
            else if (entry.Text.Length == 0 && entry.OnSelected == null)
            {
                Windows.AppendMenuW(menu, MF.MF_SEPARATOR, 0, null);
            }
            else
            {
                if (next >= 0xF000)
                    return;

                var id = next;
                next += 0x10;
                if (entry.Checked)
                    flags |= MF.MF_CHECKED;
                fixed (char* p = entry.Text)
                {
                    Windows.AppendMenuW(menu, MF.MF_STRING | flags, id, p);
                }

                var action = entry.OnSelected ?? (() => { });
                window.Items[id] = (entry.Text, action);
            }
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

        var texts = new List<string>();
        SystemMenuWalk(Windows.GetSystemMenu((HWND)hWnd, BOOL.FALSE), string.Empty, texts);
        return texts.ToArray();
    }

    private static unsafe void SystemMenuWalk(HMENU menu, string indent, List<string> texts)
    {
        var count = Windows.GetMenuItemCount(menu);
        var buffer = stackalloc char[256];
        for (var i = 0; i < count; i++)
        {
            var length = Windows.GetMenuStringW(menu, (uint)i, buffer, 256, MF.MF_BYPOSITION);
            var text = new string(buffer, 0, Math.Max(length, 0));
            var state = Windows.GetMenuState(menu, (uint)i, MF.MF_BYPOSITION);
            var sub = Windows.GetSubMenu(menu, i);
            if (sub != HMENU.NULL)
            {
                texts.Add($"{indent}{((state & MF.MF_GRAYED) != 0 ? "(off) " : "")}{text}>");
                SystemMenuWalk(sub, indent + "  ", texts);
            }
            else if ((state & MF.MF_SEPARATOR) != 0)
            {
                texts.Add(indent + "-");
            }
            else
            {
                texts.Add($"{indent}{((state & MF.MF_GRAYED) != 0 ? "(off) " : "")}{text}{((state & MF.MF_CHECKED) != 0 ? " ☑" : "")}");
            }
        }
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

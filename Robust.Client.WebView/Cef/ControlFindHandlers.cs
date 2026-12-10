using Xilium.CefGlue;

namespace Robust.Client.WebView.Cef;

/// <summary>
/// Keys the page did not use: Ctrl+F and F3 ask the control for find in page, as in a normal browser.
/// CEF calls this on the main thread (the message loop runs there).
/// </summary>
internal sealed class ControlKeyboardHandler(WebViewControl owner) : CefKeyboardHandler
{
    private const int VkF = 0x46;
    private const int VkF3 = 0x72;

    protected override bool OnKeyEvent(CefBrowser browser, CefKeyEvent keyEvent, System.IntPtr osEvent)
    {
        if (keyEvent.EventType != CefKeyEventType.RawKeyDown || owner.Disposed)
            return false;

        var mods = keyEvent.Modifiers & (CefEventFlags.ControlDown | CefEventFlags.AltDown | CefEventFlags.ShiftDown);
        if (keyEvent.WindowsKeyCode == VkF && mods == CefEventFlags.ControlDown)
            return owner.RaiseFindShortcut(FindShortcut.Open);

        if (keyEvent.WindowsKeyCode == VkF3 && (mods & ~CefEventFlags.ShiftDown) == 0)
            return owner.RaiseFindShortcut(mods == 0 ? FindShortcut.Next : FindShortcut.Previous);

        return false;
    }
}

/// <summary>Results of <see cref="WebViewControl.Find"/> (main thread).</summary>
internal sealed class ControlFindHandler(WebViewControl owner) : CefFindHandler
{
    protected override void OnFindResult(CefBrowser browser, int identifier, int count, CefRectangle selectionRect,
        int activeMatchOrdinal, bool finalUpdate)
    {
        if (!owner.Disposed)
            owner.RaiseFindResult(new FindResult(count, activeMatchOrdinal, finalUpdate));
    }
}

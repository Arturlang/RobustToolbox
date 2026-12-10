namespace Robust.Client.WebView
{
    /// <summary>A find key of a browser: Ctrl+F (open), F3 (next), Shift+F3 (previous).</summary>
    public enum FindShortcut : byte
    {
        Open,
        Next,
        Previous
    }

    /// <summary>A find in page result: match count, the active match (1-based, 0: none), and if it is the last update.</summary>
    public readonly record struct FindResult(int Count, int ActiveMatch, bool Final);
}

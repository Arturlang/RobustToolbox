using Robust.Shared.Configuration;

namespace Robust.Client.WebView;

// ReSharper disable once InconsistentNaming
/// <summary>
/// CVars for <c>Robust.Client.WebView</c>
/// </summary>
[CVarDefs]
public static class WCVars
{
    /// <summary>
    /// Enable the <c>res://</c> protocol inside WebView browsers, allowing access to the Robust resources.
    /// </summary>
    public static readonly CVarDef<bool> WebResProtocol =
        CVarDef.Create("web.res_protocol", true, CVar.CLIENTONLY);

    /// <summary>
    /// Overrides the default CEF user-agent when set to a non-empty string.
    /// </summary>
    public static readonly CVarDef<string> WebUserAgentOverride =
        CVarDef.Create("web.user_agent", "", CVar.CLIENTONLY);

    /// <summary>
    /// If true, use headless WebView implementation even with graphical client (turn off CEF).
    /// </summary>
    public static readonly CVarDef<bool> WebHeadless =
        CVarDef.Create("web.headless", false, CVar.CLIENTONLY);

    /// <summary>
    /// Milliseconds a browser can keep a frame of another size than its control before it is asked for a frame
    /// again. CEF can paint no frame at a new size until the page changes. 0 = never ask again.
    /// </summary>
    public static readonly CVarDef<int> WebSizeRepaintMs =
        CVarDef.Create("web.size_repaint_ms", 100, CVar.CLIENTONLY);

    /// <summary>
    /// Comma-separated page origins (e.g. <c>http://127.0.0.1</c>) that may reach the local network and loopback
    /// without a prompt. Chromium asks a permission for this (Local Network Access); CEF shows no prompt, so the
    /// request waits until the page is closed. Other origins stay blocked.
    /// </summary>
    public static readonly CVarDef<string> WebLocalNetworkOrigins =
        CVarDef.Create("web.local_network_origins", "", CVar.CLIENTONLY);

#if TOOLS
    private const int DefaultRemoteDebugPort = 9222;
#else
    private const int DefaultRemoteDebugPort = 0;
#endif

    /// <summary>
    /// If not 0, the port number used for Chromium's remote debugging.
    /// </summary>
    public static readonly CVarDef<int> WebRemoteDebugPort =
        CVarDef.Create("web.remote_debug_port", DefaultRemoteDebugPort, CVar.CLIENTONLY);
}

using Xilium.CefGlue;

namespace Robust.Client.WebView.Cef
{
    public sealed class RobustLoadHandler : CefLoadHandler
    {
        protected override void OnLoadStart(CefBrowser browser, CefFrame frame, CefTransitionType transitionType)
        {
            base.OnLoadStart(browser, frame, transitionType);

            // A zoom kept in the profile by an older client, or a page that went to another page itself
            if (frame.IsMain)
                ResetZoom(browser);
        }

        /// <summary>
        /// Chromium keeps a page zoom (Ctrl+wheel) per host in the profile: later pages and sessions of that host
        /// open zoomed. WebView2 (BYOND 516) keeps a user zoom only for the current page. So the zoom goes back to
        /// 100% when a page is left. Do it before the next page is asked for: a reset at its start comes late, after
        /// its first layout.
        /// </summary>
        internal static void ResetZoom(CefBrowser browser)
        {
            var host = browser.GetHost();
            if (host.GetZoomLevel() != 0)
                host.SetZoomLevel(0);
        }

        protected override void OnLoadEnd(CefBrowser browser, CefFrame frame, int httpStatusCode)
        {
            base.OnLoadEnd(browser, frame, httpStatusCode);
        }
    }
}

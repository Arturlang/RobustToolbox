using Xilium.CefGlue;

namespace Robust.Client.WebView.Cef
{
    // Simple CEF client.
    internal sealed class RobustCefClient : BaseRobustCefClient
    {
        private readonly CefRenderHandler _renderHandler;
        private readonly CefRequestHandler _requestHandler;
        private readonly CefLoadHandler _loadHandler;
        private readonly CefDisplayHandler? _displayHandler;
        private readonly CefKeyboardHandler? _keyboardHandler;
        private readonly CefFindHandler? _findHandler;

        internal RobustCefClient(CefRenderHandler handler, CefRequestHandler requestHandler, CefLoadHandler loadHandler,
            CefDisplayHandler? displayHandler = null, CefKeyboardHandler? keyboardHandler = null,
            CefFindHandler? findHandler = null)
        {
            _renderHandler = handler;
            _requestHandler = requestHandler;
            _loadHandler = loadHandler;
            _displayHandler = displayHandler;
            _keyboardHandler = keyboardHandler;
            _findHandler = findHandler;
        }

        protected override CefRenderHandler GetRenderHandler() => _renderHandler;
        protected override CefRequestHandler GetRequestHandler() => _requestHandler;
        protected override CefLoadHandler GetLoadHandler() => _loadHandler;
        protected override CefDisplayHandler? GetDisplayHandler() => _displayHandler;
        protected override CefKeyboardHandler? GetKeyboardHandler() => _keyboardHandler;
        protected override CefFindHandler? GetFindHandler() => _findHandler;
    }
}

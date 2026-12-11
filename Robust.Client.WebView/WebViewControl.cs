using System;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.IoC;
using Robust.Shared.ViewVariables;

namespace Robust.Client.WebView
{
    /// <summary>
    /// An UI control that presents web content.
    /// </summary>
    public sealed partial class WebViewControl : Control, IWebViewControl, IRawInputControl
    {
        [Dependency] private IWebViewManagerInternal _webViewManager = default!;

        private readonly IWebViewControlImpl _controlImpl;
        private bool _alwaysActive;

        [ViewVariables(VVAccess.ReadWrite)]
        public string Url
        {
            get => _controlImpl.Url;
            set => _controlImpl.Url = value;
        }

        [ViewVariables(VVAccess.ReadWrite)]
        public bool AlwaysActive
        {
            get => _alwaysActive;
            set
            {
                _alwaysActive = value;

                if (_alwaysActive && !_controlImpl.IsOpen)
                {
                    UpdateIdle();
                    _controlImpl.StartBrowser();
                }
                else if (!_alwaysActive && _controlImpl.IsOpen && !IsInsideTree)
                    _controlImpl.CloseBrowser();
            }
        }

        /// <summary>
        /// Opaque page background given to the browser when it starts (null: transparent). Chromium paints the dark
        /// canvas of a page in a dark color-scheme only over an opaque background.
        /// </summary>
        public Robust.Shared.Maths.Color? PageBackground { get; set; }

        [ViewVariables] public bool IsLoading => _controlImpl.IsLoading;

        /// <summary>
        /// Pixel size of the page frame that is drawn; zero before the first paint. It differs from the control's
        /// pixel size until the browser has painted at a new size.
        /// </summary>
        [ViewVariables] public Robust.Shared.Maths.Vector2i PaintedSize => _controlImpl.PaintedSize;

        /// <summary>Frames the browser painted since it started; a new frame shows the page as it is now.</summary>
        [ViewVariables] public int PaintCount => _controlImpl.PaintCount;

        /// <summary>Asks the browser to paint the whole page again (raises <see cref="PaintCount"/>).</summary>
        public void RepaintPage()
        {
            _controlImpl.RepaintPage();
        }

        public WebViewControl()
        {
            CanKeyboardFocus = true;
            KeyboardFocusOnClick = true;
            MouseFilter = MouseFilterMode.Stop;

            IoCManager.InjectDependencies(this);

            _controlImpl = _webViewManager.MakeControlImpl(this);
        }

        protected override void EnteredTree()
        {
            base.EnteredTree();

            UpdateIdle();
            if (!_controlImpl.IsOpen)
                _controlImpl.StartBrowser();
        }

        protected override void ExitedTree()
        {
            base.ExitedTree();

            if (!_alwaysActive)
                _controlImpl.CloseBrowser();
            else
                UpdateIdle();
        }

        protected override void VisibilityChanged(bool newVisible)
        {
            base.VisibilityChanged(newVisible);

            UpdateIdle();
        }

        private bool _ownerHidden;

        /// <summary>
        /// The owner does not show the control (an OS window of its that is hidden: the UI tree does not know). An
        /// open browser that is not shown paints 10 frames a second, not 60; its page runs as before.
        /// </summary>
        public bool OwnerHidden
        {
            get => _ownerHidden;
            set
            {
                _ownerHidden = value;
                UpdateIdle();
            }
        }

        // Only the owner's word: a popup that waits to show needs its page painted while it is out of the tree
        // (OpenDream's browse() popups show after a frame at their size)
        private void UpdateIdle()
        {
            _controlImpl.SetIdle(_ownerHidden);
        }

        protected internal override void MouseMove(GUIMouseMoveEventArgs args)
        {
            base.MouseMove(args);

            _controlImpl.MouseMove(args);
        }

        protected internal override void MouseExited()
        {
            base.MouseExited();

            _controlImpl.MouseExited();
        }

        protected internal override void MouseWheel(GUIMouseWheelEventArgs args)
        {
            base.MouseWheel(args);

            _controlImpl.MouseWheel(args);
        }

        bool IRawInputControl.RawKeyEvent(in GuiRawKeyEvent guiRawEvent)
        {
            return _controlImpl.RawKeyEvent(guiRawEvent);
        }

        protected internal override void TextEntered(GUITextEnteredEventArgs args)
        {
            base.TextEntered(args);

            _controlImpl.TextEntered(args);
        }

        protected internal override void KeyboardFocusEntered()
        {
            base.KeyboardFocusEntered();

            _controlImpl.FocusEntered();
        }

        protected internal override void KeyboardFocusExited()
        {
            base.KeyboardFocusExited();

            _controlImpl.FocusExited();
        }

        protected override void Resized()
        {
            base.Resized();

            _controlImpl.Resized();
        }

        protected internal override void UIScaleChanged()
        {
            base.UIScaleChanged();

            // The browser's cached device scale factor must be refreshed, or it keeps
            // rendering at the old scale into a texture sized for the new one.
            _controlImpl.Resized();
        }

        protected internal override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            _controlImpl.Draw(handle);
        }

        public void StopLoad()
        {
            _controlImpl.StopLoad();
        }

        public void Reload()
        {
            _controlImpl.Reload();
        }

        public bool GoBack()
        {
            return _controlImpl.GoBack();
        }

        public bool GoForward()
        {
            return _controlImpl.GoForward();
        }

        public void ExecuteJavaScript(string code)
        {
            _controlImpl.ExecuteJavaScript(code);
        }

        public void AddResourceRequestHandler(Action<IRequestHandlerContext> handler)
        {
            _controlImpl.AddResourceRequestHandler(handler);
        }

        public void RemoveResourceRequestHandler(Action<IRequestHandlerContext> handler)
        {
            _controlImpl.RemoveResourceRequestHandler(handler);
        }

        public void AddBeforeBrowseHandler(Action<IBeforeBrowseContext> handler)
        {
            _controlImpl.AddBeforeBrowseHandler(handler);
        }

        public void RemoveBeforeBrowseHandler(Action<IBeforeBrowseContext> handler)
        {
            _controlImpl.RemoveBeforeBrowseHandler(handler);
        }

        /// <summary>
        /// A find key the page did not use (Ctrl+F, F3, Shift+F3). Return true to take the key.
        /// </summary>
        public event Func<FindShortcut, bool>? FindShortcutPressed;

        /// <summary>Results of <see cref="Find"/>: match count and the active match (1-based).</summary>
        public event Action<FindResult>? FindResultReceived;

        /// <summary>
        /// Finds text in the page and highlights the matches. <paramref name="findNext"/>: go to the next match of
        /// the same text; false starts a new search.
        /// </summary>
        public void Find(string text, bool forward, bool matchCase, bool findNext)
        {
            _controlImpl.Find(text, forward, matchCase, findNext);
        }

        /// <summary>Stops find in page and removes the highlights.</summary>
        public void StopFinding(bool clearSelection)
        {
            _controlImpl.StopFinding(clearSelection);
        }

        /// <summary>Page zoom on CEF's scale: 0 is 100%, each step is 1.2x.</summary>
        public double ZoomLevel
        {
            get => _controlImpl.ZoomLevel;
            set => _controlImpl.ZoomLevel = value;
        }

        internal bool RaiseFindShortcut(FindShortcut shortcut)
        {
            return FindShortcutPressed?.Invoke(shortcut) ?? false;
        }

        internal void RaiseFindResult(FindResult result)
        {
            FindResultReceived?.Invoke(result);
        }
    }
}

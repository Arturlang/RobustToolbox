using System;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Robust.Client.WebView
{
    /// <summary>
    /// Internal swappable implementation of <see cref="WebViewControl"/>.
    /// </summary>
    internal interface IWebViewControlImpl : IWebViewControl
    {
        public bool IsOpen { get; }

        /// <summary>Pixel size of the page frame that is drawn; zero before the first paint.</summary>
        Robust.Shared.Maths.Vector2i PaintedSize { get; }

        /// <summary>Frames the browser painted since it started.</summary>
        int PaintCount { get; }

        void RepaintPage();

        /// <summary>
        /// The control is not shown (out of the UI tree, or hidden): its browser, kept open (AlwaysActive), paints
        /// 10 frames a second, not 60. Its page runs as before (not a hidden page: no timer throttling).
        /// </summary>
        void SetIdle(bool idle);

        void StartBrowser();
        void CloseBrowser();
        void MouseMove(GUIMouseMoveEventArgs args);
        void MouseExited();
        void MouseWheel(GUIMouseWheelEventArgs args);
        bool RawKeyEvent(in GuiRawKeyEvent guiRawEvent);
        void TextEntered(GUITextEnteredEventArgs args);
        void Resized();
        void Draw(DrawingHandleScreen handle);
        void AddBeforeBrowseHandler(Action<IBeforeBrowseContext> handler);
        void RemoveBeforeBrowseHandler(Action<IBeforeBrowseContext> handler);
        void FocusEntered();
        void FocusExited();
        void Find(string text, bool forward, bool matchCase, bool findNext);
        void StopFinding(bool clearSelection);
        double ZoomLevel { get; set; }
    }
}

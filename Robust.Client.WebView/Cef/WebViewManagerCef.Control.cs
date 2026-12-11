using System;
using System.Collections.Generic;
using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Shared.IoC;
using Robust.Shared.Log;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using SixLabors.ImageSharp.PixelFormats;
using Xilium.CefGlue;
using static Robust.Client.WebView.Cef.CefKeyCodes.ChromiumKeyboardCode;
using static Robust.Client.Input.Keyboard;

namespace Robust.Client.WebView.Cef
{
    internal partial class WebViewManagerCef
    {
        private readonly List<ControlImpl> _activeControls = new();

        private static readonly ProtoId<ShaderPrototype> _bgraShader = "bgra";

        public IWebViewControlImpl MakeControlImpl(WebViewControl owner)
        {
            var shader = _prototypeManager.Index(_bgraShader);
            var shaderInstance = shader.Instance();
            var impl =  new ControlImpl(this, owner, shaderInstance);
            _dependencyCollection.InjectDependencies(impl);
            return impl;
        }

        private sealed partial class ControlImpl : IWebViewControlImpl
        {
            private static readonly Dictionary<Key, CefKeyCodes.ChromiumKeyboardCode> KeyMap = new()
            {
                [Key.A] = VKEY_A,
                [Key.B] = VKEY_B,
                [Key.C] = VKEY_C,
                [Key.D] = VKEY_D,
                [Key.E] = VKEY_E,
                [Key.F] = VKEY_F,
                [Key.G] = VKEY_G,
                [Key.H] = VKEY_H,
                [Key.I] = VKEY_I,
                [Key.J] = VKEY_J,
                [Key.K] = VKEY_K,
                [Key.L] = VKEY_L,
                [Key.M] = VKEY_M,
                [Key.N] = VKEY_N,
                [Key.O] = VKEY_O,
                [Key.P] = VKEY_P,
                [Key.Q] = VKEY_Q,
                [Key.R] = VKEY_R,
                [Key.S] = VKEY_S,
                [Key.T] = VKEY_T,
                [Key.U] = VKEY_U,
                [Key.V] = VKEY_V,
                [Key.W] = VKEY_W,
                [Key.X] = VKEY_X,
                [Key.Y] = VKEY_Y,
                [Key.Z] = VKEY_Z,
                [Key.Num0] = VKEY_0,
                [Key.Num1] = VKEY_1,
                [Key.Num2] = VKEY_2,
                [Key.Num3] = VKEY_3,
                [Key.Num4] = VKEY_4,
                [Key.Num5] = VKEY_5,
                [Key.Num6] = VKEY_6,
                [Key.Num7] = VKEY_7,
                [Key.Num8] = VKEY_8,
                [Key.Num9] = VKEY_9,
                [Key.NumpadNum0] = VKEY_NUMPAD0,
                [Key.NumpadNum1] = VKEY_NUMPAD1,
                [Key.NumpadNum2] = VKEY_NUMPAD2,
                [Key.NumpadNum3] = VKEY_NUMPAD3,
                [Key.NumpadNum4] = VKEY_NUMPAD4,
                [Key.NumpadNum5] = VKEY_NUMPAD5,
                [Key.NumpadNum6] = VKEY_NUMPAD6,
                [Key.NumpadNum7] = VKEY_NUMPAD7,
                [Key.NumpadNum8] = VKEY_NUMPAD8,
                [Key.NumpadNum9] = VKEY_NUMPAD9,
                [Key.Escape] = VKEY_ESCAPE,
                [Key.Control] = VKEY_CONTROL,
                [Key.Shift] = VKEY_SHIFT,
                [Key.Alt] = VKEY_MENU,
                [Key.LSystem] = VKEY_LWIN,
                [Key.RSystem] = VKEY_RWIN,
                [Key.LBracket] = VKEY_OEM_4,
                [Key.RBracket] = VKEY_OEM_6,
                [Key.SemiColon] = VKEY_OEM_1,
                [Key.Comma] = VKEY_OEM_COMMA,
                [Key.Period] = VKEY_OEM_PERIOD,
                [Key.Apostrophe] = VKEY_OEM_7,
                [Key.Slash] = VKEY_OEM_2,
                [Key.BackSlash] = VKEY_OEM_5,
                [Key.Tilde] = VKEY_OEM_3,
                [Key.Equal] = VKEY_OEM_PLUS,
                [Key.Space] = VKEY_SPACE,
                [Key.Return] = VKEY_RETURN,
                [Key.BackSpace] = VKEY_BACK,
                [Key.Tab] = VKEY_TAB,
                [Key.PageUp] = VKEY_PRIOR,
                [Key.PageDown] = VKEY_NEXT,
                [Key.End] = VKEY_END,
                [Key.Home] = VKEY_HOME,
                [Key.Insert] = VKEY_INSERT,
                [Key.Delete] = VKEY_DELETE,
                [Key.Minus] = VKEY_OEM_MINUS,
                [Key.NumpadAdd] = VKEY_ADD,
                [Key.NumpadSubtract] = VKEY_SUBTRACT,
                [Key.NumpadDivide] = VKEY_DIVIDE,
                [Key.NumpadMultiply] = VKEY_MULTIPLY,
                [Key.NumpadDecimal] = VKEY_DECIMAL,
                [Key.Left] = VKEY_LEFT,
                [Key.Right] = VKEY_RIGHT,
                [Key.Up] = VKEY_UP,
                [Key.Down] = VKEY_DOWN,
                [Key.F1] = VKEY_F1,
                [Key.F2] = VKEY_F2,
                [Key.F3] = VKEY_F3,
                [Key.F4] = VKEY_F4,
                [Key.F5] = VKEY_F5,
                [Key.F6] = VKEY_F6,
                [Key.F7] = VKEY_F7,
                [Key.F8] = VKEY_F8,
                [Key.F9] = VKEY_F9,
                [Key.F10] = VKEY_F10,
                [Key.F11] = VKEY_F11,
                [Key.F12] = VKEY_F12,
                [Key.F13] = VKEY_F13,
                [Key.F14] = VKEY_F14,
                [Key.F15] = VKEY_F15,
                [Key.Pause] = VKEY_PAUSE,
            };

            [Dependency] private IClyde _clyde = default!;
            [Dependency] private IInputManager _inputMgr = default!;

            // Windows double click rule (default GetDoubleClickTime, SM_CXDOUBLECLK): a press of the same button
            // within 500 ms and 4 px of the last press counts on; the page gets dblclick on a count of 2
            private const long MultiClickMs = 500;
            private const int MultiClickRange = 4;
            private CefMouseButtonType _lastPressButton;
            private long _lastPressMs = -1_000_000;
            private Vector2 _lastPressPos;
            private int _clickCount = 1;

            private readonly WebViewManagerCef _manager;
            public readonly WebViewControl Owner;
            private readonly ShaderInstance _shaderInstance;

            public ControlImpl(WebViewManagerCef manager, WebViewControl owner, ShaderInstance shaderInstance)
            {
                _manager = manager;
                Owner = owner;
                _shaderInstance = shaderInstance;
            }

            private const int ScrollSpeed = 50;

            private bool _textInputActive;

            private readonly RobustRequestHandler _requestHandler = new(Logger.GetSawmill("root"));
            private LiveData? _data;
            private string _startUrl = "about:blank";

            public string Url
            {
                get => _data == null ? _startUrl : _data.Browser.GetMainFrame().Url;
                set
                {
                    if (_data == null)
                    {
                        _startUrl = value;
                    }
                    else
                    {
                        RobustLoadHandler.ResetZoom(_data.Browser);
                        _data.Browser.GetMainFrame().LoadUrl(value);
                    }
                }
            }

            public bool IsOpen => _data != null;
            public Vector2i PaintedSize => _data is { Renderer.PaintCount: > 0 }
                ? new Vector2i(_data.Renderer.Buffer.Buffer.Width, _data.Renderer.Buffer.Buffer.Height)
                : default;
            public int PaintCount => _data?.Renderer.PaintCount ?? 0;
            public bool IsLoading => _data?.Browser.IsLoading ?? false;

            public void StartBrowser()
            {
                DebugTools.AssertNull(_data);

                // A funny render handler that will allow us to render to the control.
                var renderer = new ControlRenderHandler(this);

                // A funny web cef client. This can actually be shared by multiple browsers, but I'm not sure how the
                // rendering would work in that case? TODO CEF: Investigate a way to share the web client?
                var client = new RobustCefClient(renderer, _requestHandler, new RobustLoadHandler(),
                    new ControlDisplayHandler(Owner), new ControlKeyboardHandler(Owner), new ControlFindHandler(Owner));

                var info = CefWindowInfo.Create();

                // FUNFACT: If you DO NOT set these below and set info.Width/info.Height instead, you get an external window
                // Good to know, huh? Setup is the same, except you can pass a dummy render handler to the CEF client.
                info.SetAsWindowless(IntPtr.Zero, false); // TODO CEF: Pass parent handle?
                info.WindowlessRenderingEnabled = true;

                var settings = new CefBrowserSettings()
                {
                    WindowlessFrameRate = _idle ? IdleFrameRate : 60
                };
                if (Owner.PageBackground is { } bg)
                    settings.BackgroundColor = new CefColor(255, bg.RByte, bg.GByte, bg.BByte);

                // Create the web browser! And by default, we go to about:blank.
                var browser = CefBrowserHost.CreateBrowserSync(info, client, settings, _startUrl);

                var texture = _clyde.CreateBlankTexture<Rgba32>(Vector2i.One);

                _data = new LiveData(texture, client, browser, renderer);
                _manager._activeControls.Add(this);

                // The control can already hold focus by the time its browser exists,
                // and FocusEntered would have had nothing to tell at that point.
                if (Owner.HasKeyboardFocus())
                    browser.GetHost().SetFocus(true);
            }

            public void CloseBrowser()
            {
                DebugTools.AssertNotNull(_data);

                _data!.Texture.Dispose();
                RobustLoadHandler.ResetZoom(_data.Browser);
                _data.Browser.GetHost().CloseBrowser(true);
                _data = null;
                _pendingScripts.Clear();

                _manager._activeControls.Remove(this);
            }

            private Vector2i _popupShift;
            private UIBox2i _popupBox;

            /// <summary>A point in the drawn popup list goes to CEF where CEF has the popup (it is drawn shifted)</summary>
            private (int X, int Y) ViewPoint(int x, int y)
            {
                if (_popupBox.Width > 0 && _data is { Renderer.PopupVisible: true } && _popupBox.Contains(new Vector2i(x, y)))
                    return (x - _popupShift.X, y - _popupShift.Y);

                return (x, y);
            }

            public void MouseMove(GUIMouseMoveEventArgs args)
            {
                if (_data == null)
                    return;

                // Logger.Debug();
                var modifiers = CalcMouseModifiers();
                var (mx, my) = ViewPoint((int)args.RelativePosition.X, (int)args.RelativePosition.Y);
                var mouseEvent = new CefMouseEvent(mx, my, modifiers);

                _data.Browser.GetHost().SendMouseMoveEvent(mouseEvent, false);
            }

            public void MouseExited()
            {
                if (_data == null)
                    return;

                var modifiers = CalcMouseModifiers();

                _data.Browser.GetHost().SendMouseMoveEvent(new CefMouseEvent(0, 0, modifiers), true);
            }

            public void MouseWheel(GUIMouseWheelEventArgs args)
            {
                if (_data == null)
                    return;

                var modifiers = CalcMouseModifiers();
                var (wx, wy) = ViewPoint((int)args.RelativePosition.X, (int)args.RelativePosition.Y);
                var mouseEvent = new CefMouseEvent(wx, wy, modifiers);

                _data.Browser.GetHost().SendMouseWheelEvent(
                    mouseEvent,
                    (int)args.Delta.X * ScrollSpeed,
                    (int)args.Delta.Y * ScrollSpeed);
            }

            /// <summary>The click count of a press: 2 for the second press of a double click, and so on</summary>
            private int CountClick(CefMouseButtonType button, Vector2i pos)
            {
                var now = Environment.TickCount64;
                var near = Math.Abs(pos.X - _lastPressPos.X) <= MultiClickRange
                           && Math.Abs(pos.Y - _lastPressPos.Y) <= MultiClickRange;
                var count = button == _lastPressButton && near && now - _lastPressMs <= MultiClickMs
                    ? _clickCount + 1
                    : 1;
                _lastPressButton = button;
                _lastPressMs = now;
                _lastPressPos = pos;
                return count;
            }

            public bool RawKeyEvent(in GuiRawKeyEvent guiRawEvent)
            {
                if (_data == null)
                    return false;

                var host = _data.Browser.GetHost();

                if (guiRawEvent.Key is Key.MouseLeft or Key.MouseMiddle or Key.MouseRight)
                {
                    var key = guiRawEvent.Key switch
                    {
                        Key.MouseLeft => CefMouseButtonType.Left,
                        Key.MouseMiddle => CefMouseButtonType.Middle,
                        Key.MouseRight => CefMouseButtonType.Right,
                        _ => default // not possible
                    };

                    var (cx, cy) = ViewPoint(guiRawEvent.MouseRelative.X, guiRawEvent.MouseRelative.Y);
                    var mouseEvent = new CefMouseEvent(cx, cy, CefEventFlags.None);

                    // Logger.Debug($"MOUSE: {guiRawEvent.Action} {guiRawEvent.Key} {guiRawEvent.ScanCode} {key}");

                    var up = guiRawEvent.Action == RawKeyAction.Up;
                    if (!up)
                        _clickCount = CountClick(key, guiRawEvent.MouseRelative);
                    host.SendMouseClickEvent(mouseEvent, key, up, _clickCount);
                }
                else
                {
                    // TODO: Handle left/right modifier keys??
                    if (!KeyMap.TryGetValue(guiRawEvent.Key, out var vkKey))
                        vkKey = default;

                    // Logger.Debug($"{guiRawEvent.Action} {guiRawEvent.Key} {guiRawEvent.ScanCode} {vkKey}");

#if !MACOS
                    var lParam = 0;
                    lParam |= (guiRawEvent.ScanCode & 0xFF) << 16;
                    if (guiRawEvent.Action != RawKeyAction.Down)
                        lParam |= 1 << 30;

                    if (guiRawEvent.Action == RawKeyAction.Up)
                        lParam |= 1 << 31;
#else
                    var lParam = guiRawEvent.RawCode;
#endif
                    var modifiers = CalcModifiers(guiRawEvent.Key);

                    host.SendKeyEvent(new CefKeyEvent
                    {
                        // Repeats are sent as key downs, I guess?
                        EventType = guiRawEvent.Action == RawKeyAction.Up
                            ? CefKeyEventType.KeyUp
                            : CefKeyEventType.RawKeyDown,
                        NativeKeyCode = lParam,
                        // NativeKeyCode = guiRawEvent.ScanCode,
                        WindowsKeyCode = (int)vkKey,
                        IsSystemKey = false, // TODO
                        Modifiers = modifiers
                    });

                    if (guiRawEvent.Action != RawKeyAction.Up && guiRawEvent.Key == Key.Return)
                    {
                        host.SendKeyEvent(new CefKeyEvent
                        {
                            // Windows gives WM_CHAR 13 for Return (8 is backspace)
                            EventType = CefKeyEventType.Char,
                            WindowsKeyCode = '\r',
                            Character = '\r',
                            UnmodifiedCharacter = '\r',
                            NativeKeyCode = lParam,
                            Modifiers = modifiers
                        });
                    }
                }

                return true;
            }

            private CefEventFlags CalcModifiers(Key key)
            {
                CefEventFlags modifiers = default;

                if (_inputMgr.IsKeyDown(Key.Control))
                    modifiers |= CefEventFlags.ControlDown;

                if (_inputMgr.IsKeyDown(Key.Alt))
                    modifiers |= CefEventFlags.AltDown;

                if (_inputMgr.IsKeyDown(Key.Shift))
                    modifiers |= CefEventFlags.ShiftDown;

                if (_inputMgr.IsKeyDown(Key.Shift))
                    modifiers |= CefEventFlags.ShiftDown;

                return modifiers;
            }

            private CefEventFlags CalcMouseModifiers()
            {
                CefEventFlags modifiers = default;

                if (_inputMgr.IsKeyDown(Key.Control))
                    modifiers |= CefEventFlags.ControlDown;

                if (_inputMgr.IsKeyDown(Key.Alt))
                    modifiers |= CefEventFlags.AltDown;

                if (_inputMgr.IsKeyDown(Key.Shift))
                    modifiers |= CefEventFlags.ShiftDown;

                if (_inputMgr.IsKeyDown(Key.Shift))
                    modifiers |= CefEventFlags.ShiftDown;

                if (_inputMgr.IsKeyDown(Key.MouseLeft))
                    modifiers |= CefEventFlags.LeftMouseButton;

                if (_inputMgr.IsKeyDown(Key.MouseMiddle))
                    modifiers |= CefEventFlags.MiddleMouseButton;

                if (_inputMgr.IsKeyDown(Key.MouseRight))
                    modifiers |= CefEventFlags.RightMouseButton;

                return modifiers;
            }

            public void TextEntered(GUITextEnteredEventArgs args)
            {
                if (_data == null)
                    return;

                var host = _data.Browser.GetHost();

                foreach (var chr in args.Text)
                {
                    host.SendKeyEvent(new CefKeyEvent
                    {
                        EventType = CefKeyEventType.Char,
                        WindowsKeyCode = chr,
                        Character = chr,
                        UnmodifiedCharacter = chr
                    });
                }
            }

            /// <summary>
            /// The page's view size: the control's size, or its last size while it has none (a control that is
            /// moved to another parent is 0x0 for a moment). The page kept a 1x1 view for up to 2 s then, and
            /// a page that laid itself out in that time saw no room (OpenDream: TGMC's chat found no scroll box).
            /// </summary>
            internal Vector2 ViewSize => _viewSize.X >= 1 && _viewSize.Y >= 1 ? _viewSize : Owner.Size;

            private Vector2 _viewSize;

            public void Resized()
            {
                var size = Owner.Size;
                if (size.X < 1 || size.Y < 1)
                {
                    if (_viewSize.X >= 1 && _viewSize.Y >= 1)
                        return;
                }
                else
                {
                    _viewSize = size;
                }

                if (_data == null)
                    return;

                _data.Browser.GetHost().NotifyMoveOrResizeStarted();
                // CEF caches the DeviceScaleFactor from GetScreenInfo at browser creation.
                // If the control was created before being parented/laid out (UIScale 1.0),
                // the browser keeps painting at the stale scale into a texture sized with
                // the real scale, leaving part of the control blank. Force a re-query.
                _data.Browser.GetHost().NotifyScreenInfoChanged();
                // The texture keeps the last frame until the browser paints at the new size (see Draw).
                // Do not Invalidate here: CEF then copies the old frame, and the first frame at the new size, which
                // comes some ms later, is dropped as too soon after it. A page that does not change then kept the
                // old frame until it changed (1 resize in 5 in scenes/paintstall).
                _data.Browser.GetHost().WasResized();
                _sizeRepaintClock.Restart();
                Wake();
            }

            // An Invalidate (RepaintPage) just before a resize can drop the frame at the new size the same way
            private readonly System.Diagnostics.Stopwatch _sizeRepaintClock = new();

            /// <summary>
            /// Asks for a new frame if the last frame is not at the control's size for <paramref name="waitMs"/>.
            /// Called each frame.
            /// </summary>
            public void CheckPaintedSize(int waitMs)
            {
                if (waitMs <= 0 || _data is not { Renderer.PaintCount: > 0 } || Owner.Disposed)
                    return;

                var want = Owner.PixelSize;
                var painted = PaintedSize;
                if (want.X <= 0 || want.Y <= 0 ||
                    (Math.Abs(painted.X - want.X) <= 1 && Math.Abs(painted.Y - want.Y) <= 1))
                    return;

                if (_sizeRepaintClock.IsRunning && _sizeRepaintClock.ElapsedMilliseconds < waitMs)
                    return;

                _sizeRepaintClock.Restart();
                _data.Browser.GetHost().Invalidate(CefPaintElementType.View);
            }

            public void Draw(DrawingHandleScreen handle)
            {
                if (_data == null)
                    return;

                // update texture only when CEF has rendered new content
                if (_data.Renderer.IsDirty)
                {
                    _data.Renderer.IsDirty = false;

                    var bufImg = _data.Renderer.Buffer.Buffer;
                    if (_data.Texture.Size != new Vector2i(bufImg.Width, bufImg.Height))
                    {
                        _data.Texture.Dispose();
                        _data.Texture = _clyde.CreateBlankTexture<Rgba32>((bufImg.Width, bufImg.Height));
                    }

                    _data.Texture.SetSubImage(Vector2i.Zero, bufImg, new UIBox2i(0, 0, bufImg.Width, bufImg.Height));

                    var popup = _data.Renderer.PopupBuffer.Buffer;
                    if (_data.Renderer.PopupVisible && popup.Width > 1)
                    {
                        // Kept inside the view, as CEF's own OSR sample does; mouse points are moved back by the shift
                        var rect = _data.Renderer.PopupRect;
                        var x = Math.Max(0, Math.Min(rect.X, bufImg.Width - popup.Width));
                        var y = Math.Max(0, Math.Min(rect.Y, bufImg.Height - popup.Height));
                        _popupShift = new Vector2i(x - rect.X, y - rect.Y);
                        _popupBox = UIBox2i.FromDimensions(x, y, popup.Width, popup.Height);
                        var w = Math.Min(popup.Width, bufImg.Width - x);
                        var h = Math.Min(popup.Height, bufImg.Height - y);
                        if (w > 0 && h > 0)
                            _data.Texture.SetSubImage(new Vector2i(x, y), popup, new UIBox2i(0, 0, w, h));
                    }
                    else
                    {
                        _popupBox = default;
                    }
                }

                handle.UseShader(_shaderInstance);
                // A frame of another size (painted before a resize) fills the control, scaled, until the browser
                // paints at the new size: no blank or clipped edges.
                var size = Owner.PixelSize;
                if (_data.Texture.Size == size)
                    handle.DrawTexture(_data.Texture, Vector2.Zero);
                else
                    handle.DrawTextureRect(_data.Texture, UIBox2.FromDimensions(Vector2.Zero, size));
            }

            public void RepaintPage()
            {
                _data?.Browser.GetHost().Invalidate(CefPaintElementType.View);
            }

            // A control not shown paints 10 frames a second: a hidden /tg/ tgui_say page painted 62 frames a second.
            // Not less: the frame timer takes up to a frame to see the rate go back to 60 when shown (at 1 a
            // second scenes/sayfocus failed 1 run in 4: the page read the old scale)
            private const int IdleFrameRate = 10;
            private bool _idle;

            /// <summary>Frames the browser painted while the control was idle (test probe)</summary>
            public int IdlePaints;

            // An idle browser that was resized (or its screen scale changed) paints at 60 frames for a second: the
            // page's resize and devicePixelRatio handlers run in frames (requestAnimationFrame); at 1 frame a second
            // a hidden tgui_say page set its size from the old scale (scenes/sayfocus)
            private bool _awake;
            private readonly System.Diagnostics.Stopwatch _wakeClock = new();

            private void Wake()
            {
                if (!_idle || _data == null)
                    return;

                _wakeClock.Restart();
                if (_awake)
                    return;

                _awake = true;
                _data.Browser.GetHost().SetWindowlessFrameRate(60);
            }

            /// <summary>Each frame (WebViewManagerCef.Update): an idle browser woken by a resize goes back to idle</summary>
            public void CheckIdle()
            {
                if (!_awake || _wakeClock.ElapsedMilliseconds < 1000)
                    return;

                _awake = false;
                if (_idle && _data != null)
                    _data.Browser.GetHost().SetWindowlessFrameRate(IdleFrameRate);
            }

            public void SetIdle(bool idle)
            {
                if (_idle == idle)
                    return;

                _idle = idle;
                _awake = false;
                if (_data == null)
                    return;

                var host = _data.Browser.GetHost();
                host.SetWindowlessFrameRate(idle ? IdleFrameRate : 60);
                // Shown again: a frame now, not at the next change of the page
                if (!idle)
                    host.Invalidate(CefPaintElementType.View);
            }

            public void Find(string text, bool forward, bool matchCase, bool findNext)
            {
                _data?.Browser.GetHost().Find(text, forward, matchCase, findNext);
            }

            public void StopFinding(bool clearSelection)
            {
                _data?.Browser.GetHost().StopFinding(clearSelection);
            }

            public double ZoomLevel
            {
                get => _data?.Browser.GetHost().GetZoomLevel() ?? 0;
                set => _data?.Browser.GetHost().SetZoomLevel(value);
            }

            public void StopLoad()
            {
                if (_data == null)
                    throw new InvalidOperationException();

                _data.Browser.StopLoad();
            }

            public void Reload()
            {
                if (_data == null)
                    throw new InvalidOperationException();

                _data.Browser.Reload();
            }

            public bool GoBack()
            {
                if (_data == null)
                    throw new InvalidOperationException();

                if (!_data.Browser.CanGoBack)
                    return false;

                _data.Browser.GoBack();
                return true;
            }

            public bool GoForward()
            {
                if (_data == null)
                    throw new InvalidOperationException();

                if (!_data.Browser.CanGoForward)
                    return false;

                _data.Browser.GoForward();
                return true;
            }

            public void ExecuteJavaScript(string code)
            {
                if (_data == null)
                    throw new InvalidOperationException();

                // While the first page loads, the browser can still give the initial about:blank frame as its main
                // frame: the page already runs and asks the game things (image requests come on the IO thread), but
                // the commit is not handled yet. A script sent then was lost. Such scripts wait for the page's frame.
                if (_pendingScripts.Count > 0 || IsInitialFrame())
                {
                    if (_pendingScripts.Count == 0)
                        _pendingScriptClock.Restart();
                    _pendingScripts.Add(code);
                    return;
                }

                _data.Browser.GetMainFrame().ExecuteJavaScript(code, string.Empty, 1);
            }

            private readonly List<string> _pendingScripts = new();
            private readonly System.Diagnostics.Stopwatch _pendingScriptClock = new();
            private const long PendingScriptMaxMs = 2000;

            private bool IsInitialFrame()
            {
                if (_data == null || !_data.Browser.IsLoading)
                    return false;

                var url = _data.Browser.GetMainFrame().Url;
                return string.IsNullOrEmpty(url) || url == "about:blank";
            }

            /// <summary>Sends the scripts that waited for the page's frame. Called each frame.</summary>
            public void FlushPendingScripts()
            {
                if (_pendingScripts.Count == 0 || _data == null || Owner.Disposed)
                    return;

                if (IsInitialFrame() && _pendingScriptClock.ElapsedMilliseconds < PendingScriptMaxMs)
                    return;

                var frame = _data.Browser.GetMainFrame();
                foreach (var code in _pendingScripts)
                    frame.ExecuteJavaScript(code, string.Empty, 1);
                _pendingScripts.Clear();
            }

            public void AddResourceRequestHandler(Action<IRequestHandlerContext> handler)
            {
                _requestHandler.AddResourceRequestHandler(handler);
            }

            public void RemoveResourceRequestHandler(Action<IRequestHandlerContext> handler)
            {
                _requestHandler.RemoveResourceRequestHandler(handler);
            }

            public void AddBeforeBrowseHandler(Action<IBeforeBrowseContext> handler)
            {
                _requestHandler.AddBeforeBrowseHandler(handler);
            }

            public void RemoveBeforeBrowseHandler(Action<IBeforeBrowseContext> handler)
            {
                _requestHandler.RemoveBeforeBrowseHandler(handler);
            }

            public void FocusEntered()
            {
                // Tell CEF the page is focused, not just the OS window. Without this
                // the renderer never considers itself focused, so a clicked <input>
                // gets no blinking caret and no :focus styling even though clicks and
                // typing are delivered normally.
                _data?.Browser.GetHost().SetFocus(true);

                // The OS text input stays on while the page has the keys, as in a normal browser. CEF asks for a
                // "virtual keyboard" only when the user clicks a text box, not when a script calls focus(): with
                // text input started only on that ask, a box the page focused itself got no typed letters.
                Owner.Root?.Window?.TextInputStart();
            }

            public void FocusExited()
            {
                _data?.Browser.GetHost().SetFocus(false);

                Owner.Root?.Window?.TextInputStop();
            }

            public void TextInputStart()
            {
                _textInputActive = true;
                if (Owner.HasKeyboardFocus())
                    Owner.Root?.Window?.TextInputStart();
            }

            public void TextInputStop()
            {
                // Text input stays on while focused (see FocusEntered)
                _textInputActive = false;
            }

            private sealed class LiveData
            {
                public OwnedTexture Texture;
                public readonly RobustCefClient Client;
                public readonly CefBrowser Browser;
                public readonly ControlRenderHandler Renderer;

                public LiveData(
                    OwnedTexture texture,
                    RobustCefClient client,
                    CefBrowser browser,
                    ControlRenderHandler renderer)
                {
                    Texture = texture;
                    Client = client;
                    Browser = browser;
                    Renderer = renderer;
                }
            }
        }

        private sealed class ControlRenderHandler : CefRenderHandler
        {
            public ImageBuffer Buffer { get; }
            private ControlImpl _control;
            internal volatile bool IsDirty;
            internal int PaintCount;

            internal ControlRenderHandler(ControlImpl control)
            {
                Buffer = new ImageBuffer();
                _control = control;
            }

            protected override CefAccessibilityHandler? GetAccessibilityHandler() => null;

            protected override void GetViewRect(CefBrowser browser, out CefRectangle rect)
            {
                if (_control.Owner.Disposed)
                {
                    rect = new CefRectangle();
                    return;
                }

                // TODO CEF: Do we need to pass real screen coords? Cause what we do already works...
                //var screenCoords = _control.ScreenCoordinates;
                //rect = new CefRectangle((int) screenCoords.X, (int) screenCoords.Y, (int)Math.Max(_control.Size.X, 1), (int)Math.Max(_control.Size.Y, 1));

                // We do the max between size and 1 because it will LITERALLY CRASH WITHOUT AN ERROR otherwise.
                var size = _control.ViewSize;
                rect = new CefRectangle(0, 0, (int)Math.Max(size.X, 1), (int)Math.Max(size.Y, 1));
            }

            protected override bool GetScreenInfo(CefBrowser browser, CefScreenInfo screenInfo)
            {
                if (_control.Owner.Disposed)
                    return false;

                screenInfo.DeviceScaleFactor = _control.Owner.UIScale;

                return true;
            }

            // The open list of a <select> is a popup widget: CEF paints it in a buffer of its own, at PopupRect
            // in view coordinates. It is drawn over the view.
            public ImageBuffer PopupBuffer { get; } = new();
            internal volatile bool PopupVisible;
            internal CefRectangle PopupRect;

            protected override void OnPopupShow(CefBrowser browser, bool show)
            {
                PopupVisible = show;
                IsDirty = true;
            }

            protected override void OnPopupSize(CefBrowser browser, CefRectangle rect)
            {
                if (_control.Owner.Disposed)
                    return;

                PopupRect = rect;
                IsDirty = true;
            }

            protected override void OnPaint(CefBrowser browser, CefPaintElementType type, CefRectangle[] dirtyRects,
                IntPtr buffer, int width, int height)
            {
                if (_control.Owner.Disposed)
                    return;

                var target = type == CefPaintElementType.View ? Buffer : PopupBuffer;
                foreach (var dirtyRect in dirtyRects)
                {
                    target.UpdateBuffer(width, height, buffer, dirtyRect);
                }

                if (type == CefPaintElementType.View)
                    PaintCount++;
                IsDirty = true;
            }

            protected override void OnAcceleratedPaint(
                CefBrowser browser,
                CefPaintElementType type,
                CefRectangle[] dirtyRects,
                in CefAcceleratedPaintInfo info)
            {
                // Unused, but we're forced to implement it so.. NOOP.
            }

            protected override void OnScrollOffsetChanged(CefBrowser browser, double x, double y)
            {
                if (_control.Owner.Disposed)
                    return;
            }

            protected override void OnImeCompositionRangeChanged(CefBrowser browser, CefRange selectedRange,
                CefRectangle[] characterBounds)
            {
                if (_control.Owner.Disposed)
                    return;
            }

            protected override void OnVirtualKeyboardRequested(CefBrowser browser, CefTextInputMode inputMode)
            {
                base.OnVirtualKeyboardRequested(browser, inputMode);

                // Treat virtual keyboard requests as a guide for whether we should accept text input.

                if (inputMode == CefTextInputMode.None)
                {
                    _control.TextInputStop();
                }
                else
                {
                    _control.TextInputStart();
                }
            }
        }
    }
}

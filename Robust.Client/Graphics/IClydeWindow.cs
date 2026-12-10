using System;
using System.Collections.Generic;
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using SDL3;

namespace Robust.Client.Graphics
{
    /// <summary>
    ///     Represents a single operating system window.
    /// </summary>
    [NotContentImplementable]
    public interface IClydeWindow : IDisposable
    {
        bool IsDisposed { get; }
        WindowId Id { get; }
        IRenderTarget RenderTarget { get; }
        string Title { get; set; }
        Vector2i Size { get; set; }

        /// <summary>
        /// Top left of the window's client area on the desktop, in the OS's window units (pixels on Windows and X11).
        /// Wayland cannot place windows: the set does nothing there.
        /// </summary>
        Vector2i Position { get => default; set { } }

        bool IsFocused { get; }
        bool IsMinimized { get; }
        bool IsVisible { get; set; }
        Vector2 ContentScale { get; }

        /// <summary>
        /// Enables or disables relative mouse mode for this window.
        /// </summary>
        /// <remarks>
        /// While enabled, the cursor is hidden and confined to the window, and mouse motion continues to be reported
        /// when the cursor would otherwise reach the edge of the window.
        /// </remarks>
        void SetRelativeMouseMode(bool enabled);

        /// <summary>
        /// Bring the window to the front and give it the OS keyboard focus.
        /// The OS can refuse when another program is in front.
        /// </summary>
        void Activate() { }

        /// <summary>
        ///     If set to true, the user closing the window will also <see cref="IDisposable.Dispose"/> it.
        /// </summary>
        bool DisposeOnClose { get; set; }

        /// <summary>
        ///     Fired when the user tries to close the window. Note that if <see cref="DisposeOnClose"/> is not true,
        ///     this is merely a request and the user pressing the close button does nothing.
        /// </summary>
        event Action<WindowRequestClosedEventArgs> RequestClosed;

        /// <summary>
        /// Raised when the window has been definitively closed.
        /// This means the window must not be used anymore (it is disposed).
        /// </summary>
        event Action<WindowDestroyedEventArgs> Destroyed;

        /// <summary>
        /// Raised when the window has been resized.
        /// </summary>
        event Action<WindowResizedEventArgs> Resized;

        internal void SetWindowProgress(WindowProgressState state, float value);

        /// <summary>
        /// Set the active text input area in window pixel coordinates.
        /// </summary>
        /// <param name="rect">
        /// This information is used by the OS to position overlays like IMEs or emoji pickers etc.
        /// </param>
        void TextInputSetRect(UIBox2i rect, int cursor);

        /// <summary>
        /// Indicate that the game should start accepting text input on the currently focused window.
        /// </summary>
        /// <remarks>
        /// On some platforms, this will cause an on-screen keyboard to appear.
        /// The game will also start accepting IME input if configured by the user.
        /// </remarks>
        /// <seealso cref="TextInputStop"/>
        void TextInputStart();

        /// <summary>
        /// Stop text input, opposite of <see cref="TextInputStart"/>.
        /// </summary>
        /// <seealso cref="TextInputStart"/>
        void TextInputStop();

        /// <summary>
        /// True between <see cref="TextInputStart"/> and <see cref="TextInputStop"/>: the OS sends typed text.
        /// </summary>
        bool TextInputActive => false;

        /// <summary>
        /// Adds an entry to the window's system menu (Windows: the menu of a right click on the title bar, Alt+Space).
        /// The action runs on the main thread when the user picks the entry. False where the OS has no such menu.
        /// </summary>
        bool AddSystemMenuItem(string text, Action onSelected) => false;

        /// <summary>
        /// Puts these entries (submenus, check marks, disabled entries, separators) after the system menu's own,
        /// in place of the ones set before and of those of <see cref="AddSystemMenuItem"/>. An empty list takes
        /// them away. False where the OS has no such menu.
        /// </summary>
        bool SetSystemMenuItems(IReadOnlyList<SystemMenuEntry> entries) => false;

        /// <summary>
        /// Test: the texts of the system menu entries, as the OS has them (empty where there is no such menu).
        /// A submenu is "Text>" with its entries after it, each level indented two spaces; "-" is a separator,
        /// "(off) " starts a disabled entry and " ☑" ends a checked one.
        /// </summary>
        string[] TestSystemMenuItems() => Array.Empty<string>();

        /// <summary>
        /// Test: sends the OS message of a pick of the entry with this text (Windows: WM_SYSCOMMAND to the window),
        /// with no mouse. False when the entry is not there.
        /// </summary>
        bool TestSystemMenuSelect(string text) => false;
    }

    /// <summary>An entry of <see cref="IClydeWindow.SetSystemMenuItems"/></summary>
    public sealed class SystemMenuEntry
    {
        /// <summary>Empty, with no children and no action: a separator</summary>
        public string Text = string.Empty;
        public bool Checked;
        public bool Disabled;
        /// <summary>Runs on the main thread when the user picks the entry</summary>
        public Action? OnSelected;
        /// <summary>Not empty: the entry is a submenu</summary>
        public List<SystemMenuEntry>? Children;
    }

    internal enum WindowProgressState : byte
    {
        None = SDL.SDL_ProgressState.SDL_PROGRESS_STATE_NONE,
        Indeterminate = SDL.SDL_ProgressState.SDL_PROGRESS_STATE_INDETERMINATE,
        Normal = SDL.SDL_ProgressState.SDL_PROGRESS_STATE_NORMAL,
        Paused = SDL.SDL_ProgressState.SDL_PROGRESS_STATE_PAUSED,
        Error = SDL.SDL_ProgressState.SDL_PROGRESS_STATE_ERROR
    }

    [NotContentImplementable]
    internal interface IClydeWindowInternal : IClydeWindow
    {
        nint? WindowsHWnd { get; }
    }
}

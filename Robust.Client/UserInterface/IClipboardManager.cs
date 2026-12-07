using System.Threading.Tasks;

namespace Robust.Client.UserInterface
{
    [NotContentImplementable]
    public interface IClipboardManager
    {
        Task<string> GetText();
        void SetText(string text);

        /// <summary>
        /// Puts files on the clipboard as a copy in the file manager does, so a paste in a browser attaches them.
        /// Windows only (CF_HDROP); a PNG picture goes beside the file list when given. Paths are full OS paths.
        /// False where it is not done.
        /// </summary>
        bool SetFiles(string[] paths, byte[]? png = null) => false;
    }
}

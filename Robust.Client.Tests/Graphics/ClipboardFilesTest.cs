using System;
using System.Text;
using NUnit.Framework;

namespace Robust.Client.Tests.Graphics
{
    /// <summary>The CF_HDROP data that IClipboardManager.SetFiles puts on the Windows clipboard</summary>
    [TestFixture, Parallelizable]
    internal sealed class ClipboardFilesTest
    {
        [Test]
        public void DropFiles_HeaderAndWidePaths()
        {
            var paths = new[] { @"C:\a\screenshot.png", @"C:\a\state.txt" };
            var data = Robust.Client.Graphics.Clyde.Clyde.MakeDropFiles(paths);

            // DROPFILES: pFiles (offset of the list), pt, fNC, fWide
            Assert.That(BitConverter.ToInt32(data, 0), Is.EqualTo(20));
            Assert.That(BitConverter.ToInt32(data, 4), Is.EqualTo(0));
            Assert.That(BitConverter.ToInt32(data, 8), Is.EqualTo(0));
            Assert.That(BitConverter.ToInt32(data, 12), Is.EqualTo(0));
            Assert.That(BitConverter.ToInt32(data, 16), Is.EqualTo(1));

            // Each path with a zero, then one more zero
            var list = Encoding.Unicode.GetString(data, 20, data.Length - 20);
            Assert.That(list, Is.EqualTo(@"C:\a\screenshot.png" + "\0" + @"C:\a\state.txt" + "\0" + "\0"));
        }
    }
}

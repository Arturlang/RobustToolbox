using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;

namespace Robust.Shared.Utility;

public static class ImageFormats
{
    private static bool _restricted;

    /// <summary>
    /// Image loads with the default configuration know only PNG, GIF, JPEG and BMP after this call.
    /// ImageSharp finds the format from the content of a file, so a TIFF with any name went to the TIFF decoder
    /// (advisories GHSA-v76p-62qx-wwq2 and GHSA-wmxv-xphr-5c9g in 3.1.12). No game file needs the other formats.
    /// </summary>
    public static void RestrictToGameFormats()
    {
        if (_restricted)
            return;

        _restricted = true;
        var formats = SixLabors.ImageSharp.Configuration.Default.ImageFormatsManager;
        formats.ClearImageFormatDetectors();
        formats.AddImageFormatDetector(new PngImageFormatDetector());
        formats.AddImageFormatDetector(new GifImageFormatDetector());
        formats.AddImageFormatDetector(new JpegImageFormatDetector());
        formats.AddImageFormatDetector(new BmpImageFormatDetector());
    }
}

using System;
using System.IO;
using System.Text;

namespace Robust.Client.Graphics
{
    [NotContentImplementable]
    public interface IFontManager
    {
        public void ClearFontCache();
    }
    internal interface IFontManagerInternal : IFontManager
    {
        IFontFaceHandle Load(Stream stream, int index = 0);
        IFontFaceHandle Load(IFontMemoryHandle memory, int index = 0);

        /// <summary>
        /// Load a specified font in a font collection.
        /// </summary>
        /// <param name="memory">Memory for the entire font collection.</param>
        /// <param name="postscriptName">The postscript name of the font to load.</param>
        IFontFaceHandle LoadWithPostscriptName(IFontMemoryHandle memory, string postscriptName);
        /// <param name="fullHinting">Hint TrueType outlines in x and y (FreeType interpreter 35), as Windows GDI.</param>
        IFontInstanceHandle MakeInstance(IFontFaceHandle handle, int size, bool fullHinting = false,
            FontSynthesis synthesis = FontSynthesis.None);
        void SetFontDpi(uint fontDpi);
    }

    /// <summary>
    ///     Bold and italic made from a face that has no such variant, as Windows GDI makes them.
    /// </summary>
    [Flags]
    public enum FontSynthesis : byte
    {
        None = 0,
        /// The outline 1 px wider to the right, the advance 1 px more.
        Bold = 1,
        /// The outline sheared 1/3 px to the right for each pixel above the baseline. The advance does not change.
        Oblique = 2,
    }

    internal interface IFontFaceHandle
    {

    }

    internal readonly record struct OutlinedGlyph(Texture Texture, int Left, int Top);

    internal interface IFontInstanceHandle
    {
        /// <summary>
        ///     Fetches all data needed to draw a glyph.
        /// </summary>
        bool TryGetGlyph(
            Rune codePoint,
            float scale,
            float outlineThickness,
            out CharMetrics metrics,
            out Texture? texture,
            out OutlinedGlyph? outlinedGlyph);

        Texture? GetCharTexture(Rune codePoint, float scale);
        Texture? GetCharTexture(char chr, float scale) => GetCharTexture((Rune) chr, scale);
        OutlinedGlyph? GetOutlinedChar(Rune codePoint, float scale, float thickness);
        CharMetrics? GetCharMetrics(Rune codePoint, float scale);
        CharMetrics? GetCharMetrics(char chr, float scale) => GetCharMetrics((Rune) chr, scale);

        int GetAscent(float scale);
        int GetDescent(float scale);
        int GetHeight(float scale);
        int GetLineHeight(float scale);
    }

    internal unsafe interface IFontMemoryHandle : IDisposable
    {
        byte* GetData();
        nint GetDataSize();
    }

    /// <summary>
    ///     Metrics for a single glyph in a font.
    ///     Refer to https://www.freetype.org/freetype2/docs/glyphs/glyphs-3.html for more information.
    /// </summary>
    public readonly struct CharMetrics
    {
        /// <summary>
        ///     The horizontal distance between the origin and the left of the drawn glyph.
        /// </summary>
        public readonly int BearingX;

        /// <summary>
        ///     The vertical distance between the origin and the top of the drawn glyph.
        /// </summary>
        public readonly int BearingY;

        /// <summary>
        ///     How much to advance the origin after drawing the glyph.
        /// </summary>
        public readonly int Advance;

        /// <summary>
        ///     The width of the drawn glyph.
        /// </summary>
        public readonly int Width;

        /// <summary>
        ///     The height of the drawn glyph.
        /// </summary>
        public readonly int Height;

        public CharMetrics(int bearingX, int bearingY, int advance, int width, int height)
        {
            BearingX = bearingX;
            BearingY = bearingY;
            Advance = advance;
            Width = width;
            Height = height;
        }
    }
}

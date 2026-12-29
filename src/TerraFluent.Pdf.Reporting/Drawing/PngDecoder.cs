using System.IO.Compression;

namespace TerraFluent.Pdf.Reporting.Drawing;

/// <summary>
/// Minimal pure-C# PNG decoder that produces flat 24-bit RGB pixel data plus an
/// optional alpha channel.
/// Supports color types 2 (RGB) and 6 (RGBA) at bit depth 8, and 0 (grayscale)
/// and 3 (indexed/palette) at bit depths 1, 2, 4 and 8. Interlaced PNGs are not
/// supported.
/// Alpha is extracted only from colour type 6; indexed transparency (tRNS) is
/// not supported and decodes as opaque.
/// </summary>
internal static class PngDecoder
{
    // Standard 8-byte PNG file signature
    private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    /// <summary>
    /// Decodes a PNG stream and returns a flat row-major array of RGB bytes
    /// (3 bytes per pixel, top-to-bottom, left-to-right).
    /// <paramref name="alpha"/> receives one byte per pixel for RGBA images that
    /// actually use transparency, or <c>null</c> when the image is fully opaque.
    /// </summary>
    internal static byte[] Decode(Stream stream, out int width, out int height, out byte[]? alpha)
    {
        ValidateSignature(stream);

        int imgWidth = 0, imgHeight = 0, colorType = 0, bitDepth = 0;
        byte[]? palette = null;
        var idatChunks = new List<byte[]>();

        // Read chunks until IEND
        while (true)
        {
            var lenBuf = new byte[4];
            if (stream.Read(lenBuf, 0, 4) < 4) break;
            int len = ReadBigEndianInt32(lenBuf);

            var typeBuf = new byte[4];
            stream.ReadExactly(typeBuf, 0, 4);
            string chunkType = System.Text.Encoding.ASCII.GetString(typeBuf);

            var data = new byte[len];
            if (len > 0) stream.ReadExactly(data, 0, len);
            stream.ReadExactly(new byte[4], 0, 4); // skip CRC

            switch (chunkType)
            {
                case "IHDR":
                    imgWidth  = ReadBigEndianInt32(data, 0);
                    imgHeight = ReadBigEndianInt32(data, 4);
                    bitDepth  = data[8];
                    colorType = data[9];
                    if (colorType is not (0 or 2 or 3 or 6))
                        throw new NotSupportedException(
                            $"PNG color type {colorType} is not supported; use grayscale (0), RGB (2), indexed (3), or RGBA (6).");
                    if (bitDepth != 8 && !(colorType is 0 or 3 && bitDepth is 1 or 2 or 4))
                        throw new NotSupportedException(
                            $"PNG bit depth {bitDepth} is not supported for color type {colorType}; " +
                            "use 8 bits per channel, or 1, 2 or 4 bits for grayscale and indexed PNGs.");
                    if (data[12] != 0) // interlace method
                        throw new NotSupportedException("Interlaced PNGs are not supported.");
                    break;

                case "PLTE":
                    // Palette: 3 bytes (R, G, B) per entry
                    palette = data;
                    break;

                case "IDAT":
                    idatChunks.Add(data);
                    break;

                case "IEND":
                    goto parseDone;
            }
        }
        parseDone:

        width  = imgWidth;
        height = imgHeight;

        // Concatenate all IDAT chunks into one buffer
        int totalLen = idatChunks.Sum(c => c.Length);
        var idatAll  = new byte[totalLen];
        int pos      = 0;
        foreach (var chunk in idatChunks) { chunk.CopyTo(idatAll, pos); pos += chunk.Length; }

        // Decompress: idatAll is a zlib stream (2-byte header + deflate data + 4-byte Adler32)
        // ZLibStream handles the zlib framing transparently.
        using var compressedMs = new MemoryStream(idatAll);
        using var zlib         = new ZLibStream(compressedMs, CompressionMode.Decompress);
        using var rawMs        = new MemoryStream();
        zlib.CopyTo(rawMs);
        byte[] raw = rawMs.ToArray();

        return Unfilter(raw, imgWidth, imgHeight, colorType, bitDepth, palette, out alpha);
    }

    // ------------------------------------------------------------
    //  PNG row un-filtering
    // ------------------------------------------------------------

    private static byte[] Unfilter(byte[] raw, int width, int height, int colorType, int bitDepth,
        byte[]? palette, out byte[]? alpha)
    {
        // Alpha channel is only present in RGBA (type 6); collected per pixel,
        // returned as null when the image turns out to be fully opaque.
        byte[]? alphaBytes = colorType == 6 ? new byte[width * height] : null;
        bool anyTransparency = false;

        // Bytes per source pixel in the filtered data stream. Below 8 bits several
        // pixels share a byte, and the row filters work on whole bytes (bpp = 1).
        int srcBpp = colorType switch
        {
            2 => 3,   // RGB
            6 => 4,   // RGBA
            _ => 1,   // grayscale level or palette index
        };

        // Rows start on a byte boundary, so the last byte of a packed row can hold padding bits
        int rowBytes  = bitDepth == 8 ? width * srcBpp : (int)(((long)width * bitDepth + 7) / 8);
        int rowStride = rowBytes + 1; // +1 for the filter-type byte at the start of each row
        int maxSample = (1 << bitDepth) - 1;
        var rgb       = new byte[width * height * 3];
        int dstOffset = 0;

        var prevRow = new byte[rowBytes]; // previous unfiltered row (all-zeros for first row)

        for (int y = 0; y < height; y++)
        {
            int    rowStart = y * rowStride;
            byte   filter   = raw[rowStart];
            var    row      = new byte[rowBytes];

            // Copy raw (still-filtered) bytes into row buffer
            Buffer.BlockCopy(raw, rowStart + 1, row, 0, row.Length);

            // Apply the inverse of the PNG row filter in-place
            ApplyInverseFilter(row, prevRow, filter, srcBpp);

            // Convert source pixels to 24-bit RGB output
            for (int x = 0; x < width; x++)
            {
                switch (colorType)
                {
                    case 0: // Grayscale - scale the level to 0-255
                        byte gray = (byte)(ReadSample(row, x, bitDepth) * 255 / maxSample);
                        rgb[dstOffset++] = gray;
                        rgb[dstOffset++] = gray;
                        rgb[dstOffset++] = gray;
                        break;
                    case 2: // RGB - copy directly
                        rgb[dstOffset++] = row[x * 3];
                        rgb[dstOffset++] = row[x * 3 + 1];
                        rgb[dstOffset++] = row[x * 3 + 2];
                        break;
                    case 6: // RGBA - RGB copied, alpha collected for a /SMask
                        rgb[dstOffset++] = row[x * 4];
                        rgb[dstOffset++] = row[x * 4 + 1];
                        rgb[dstOffset++] = row[x * 4 + 2];
                        byte a = row[x * 4 + 3];
                        alphaBytes![y * width + x] = a;
                        if (a != 0xFF) anyTransparency = true;
                        break;
                    case 3: // Indexed - look up colour in palette
                        int pi = ReadSample(row, x, bitDepth) * 3;
                        rgb[dstOffset++] = palette![pi];
                        rgb[dstOffset++] = palette![pi + 1];
                        rgb[dstOffset++] = palette![pi + 2];
                        break;
                }
            }

            prevRow = row;
        }

        alpha = anyTransparency ? alphaBytes : null;
        return rgb;
    }

    private static void ApplyInverseFilter(byte[] row, byte[] prev, byte filter, int bpp)
    {
        switch (filter)
        {
            case 0: break; // None - no transformation

            case 1: // Sub - each byte is predicted from the byte bpp positions to the left
                for (int i = bpp; i < row.Length; i++)
                    row[i] = (byte)(row[i] + row[i - bpp]);
                break;

            case 2: // Up - each byte is predicted from the byte above it in the previous row
                for (int i = 0; i < row.Length; i++)
                    row[i] = (byte)(row[i] + prev[i]);
                break;

            case 3: // Average - predicted from floor((left + above) / 2)
                for (int i = 0; i < row.Length; i++)
                {
                    int left  = i >= bpp ? row[i - bpp] : 0;
                    int above = prev[i];
                    row[i] = (byte)(row[i] + (left + above) / 2);
                }
                break;

            case 4: // Paeth - predicted by the Paeth predictor function
                for (int i = 0; i < row.Length; i++)
                {
                    int left      = i >= bpp ? row[i - bpp] : 0;
                    int above     = prev[i];
                    int upperLeft = i >= bpp ? prev[i - bpp] : 0;
                    row[i] = (byte)(row[i] + PaethPredictor(left, above, upperLeft));
                }
                break;
        }
    }

    // ------------------------------------------------------------
    //  Helpers
    // ------------------------------------------------------------

    private static void ValidateSignature(Stream stream)
    {
        var sig = new byte[8];
        stream.ReadExactly(sig, 0, 8);
        for (int i = 0; i < 8; i++)
            if (sig[i] != Signature[i])
                throw new InvalidDataException("Stream does not begin with a valid PNG signature.");
    }

    // Reads the x-th single-channel sample of a row; packed samples start at the high bits
    private static int ReadSample(byte[] row, int x, int bitDepth)
    {
        if (bitDepth == 8) return row[x];
        int shift = 8 - bitDepth - x * bitDepth % 8;
        return (row[x * bitDepth / 8] >> shift) & ((1 << bitDepth) - 1);
    }

    // PNG stores multi-byte integers in big-endian order
    private static int ReadBigEndianInt32(byte[] buf, int offset = 0) =>
        (buf[offset] << 24) | (buf[offset + 1] << 16) | (buf[offset + 2] << 8) | buf[offset + 3];

    // Paeth predictor: selects the nearest of left, above, or upper-left
    private static int PaethPredictor(int a, int b, int c)
    {
        int p  = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc)             return b;
        return c;
    }
}

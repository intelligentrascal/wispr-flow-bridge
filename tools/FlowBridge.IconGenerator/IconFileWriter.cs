using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FlowBridge.IconGenerator;

/// <summary>
/// Serializes rendered frames into a classic multi-resolution <c>.ico</c>
/// (ICONDIR + BMP-format entries, 32bpp BGRA with an all-zero AND mask).
/// The BMP entry format is used (not PNG-compressed entries) because it is the
/// most widely compatible and is fully deterministic - the output is pure
/// function of the input bitmaps, so regeneration is byte-identical.
/// </summary>
public static class IconFileWriter
{
    /// <summary>Writes the frames (one per supported size) to <paramref name="stream"/>.</summary>
    public static void Write(IReadOnlyList<Bitmap> frames, Stream stream)
    {
        if (frames.Count == 0)
        {
            throw new ArgumentException("at least one frame is required", nameof(frames));
        }

        var images = new byte[frames.Count][];
        var offsets = new int[frames.Count];

        var headerSize = 6 + frames.Count * 16;
        var offset = headerSize;
        for (var i = 0; i < frames.Count; i++)
        {
            var size = frames[i].Width;
            if (size != frames[i].Height)
            {
                throw new ArgumentException($"frame {i} is not square ({size}x{frames[i].Height})", nameof(frames));
            }

            images[i] = EncodeBmpFrame(frames[i], size);
            offsets[i] = offset;
            offset += images[i].Length;
        }

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((short)0); // reserved
        writer.Write((short)1); // type: icon
        writer.Write((short)frames.Count);

        for (var i = 0; i < frames.Count; i++)
        {
            var size = frames[i].Width;
            writer.Write((byte)(size >= 256 ? 0 : size)); // width (0 = 256)
            writer.Write((byte)(size >= 256 ? 0 : size)); // height (0 = 256)
            writer.Write((byte)0); // color count
            writer.Write((byte)0); // reserved
            writer.Write((short)1); // planes
            writer.Write((short)32); // bits per pixel
            writer.Write(images[i].Length);
            writer.Write(offsets[i]);
        }

        foreach (var image in images)
        {
            writer.Write(image);
        }
    }

    private static byte[] EncodeBmpFrame(Bitmap bitmap, int size)
    {
        // Lock the ARGB pixel buffer so the writer is a pure function of the
        // rendered pixels - no bitmap serialization side effects.
        var rect = new Rectangle(0, 0, size, size);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var stride = data.Stride;
            var pixels = new byte[Math.Abs(stride) * size];
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            var bottomUp = stride < 0;

            var maskRowBytes = ((size + 31) / 32) * 4; // 1bpp AND mask, rows padded to 4 bytes
            var image = new byte[40 + stride * size + maskRowBytes * size];

            // BITMAPINFOHEADER, written to its own buffer so the data section
            // below can start at a fixed offset.
            using var headerStream = new MemoryStream();
            using (var bmp = new BinaryWriter(headerStream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                bmp.Write(40); // biSize
                bmp.Write(size); // biWidth
                bmp.Write(size * 2); // biHeight (XOR + AND masks)
                bmp.Write((short)1); // biPlanes
                bmp.Write((short)32); // biBitCount
                bmp.Write(0); // biCompression (BI_RGB)
                bmp.Write(0); // biSizeImage
                bmp.Write(0); // biXPelsPerMeter
                bmp.Write(0); // biYPelsPerMeter
                bmp.Write(0); // biClrUsed
                bmp.Write(0); // biClrImportant
            }

            var header = headerStream.ToArray();
            Array.Copy(header, image, header.Length);

            // XOR mask: BGRA rows, bottom-up. GDI+ buffers are top-down with
            // positive stride; the ICO wants the first row in the file to be the
            // bottom row, so walk rows in reverse. ARGB → BGRA byte swap.
            var pixelOffset = 40;
            for (var row = 0; row < size; row++)
            {
                var srcRow = bottomUp ? row : size - 1 - row;
                var src = srcRow * stride;
                for (var col = 0; col < size; col++)
                {
                    image[pixelOffset + col * 4 + 0] = pixels[src + col * 4 + 2]; // B
                    image[pixelOffset + col * 4 + 1] = pixels[src + col * 4 + 1]; // G
                    image[pixelOffset + col * 4 + 2] = pixels[src + col * 4 + 0]; // R
                    image[pixelOffset + col * 4 + 3] = pixels[src + col * 4 + 3]; // A
                }

                pixelOffset += stride;
            }

            // AND mask: all zeros (transparent outside the XOR pixels is already
            // encoded in the alpha channel; a zero mask means "use alpha").
            var maskOffset = 40 + stride * size;
            for (var row = 0; row < size; row++)
            {
                for (var b = 0; b < maskRowBytes; b++)
                {
                    image[maskOffset + b] = 0;
                }

                maskOffset += maskRowBytes;
            }

            return image;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}

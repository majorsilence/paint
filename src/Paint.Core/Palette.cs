// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>The 28 colours of the colour box, and the RIFF .pal files they are kept in.</summary>
public static class Palette
{
    public const int Count = 28;

    /// <summary>Two rows of fourteen: all of the top row first.</summary>
    public static SKColor[] Default () => new uint[] {
        0x000000, 0x808080, 0x800000, 0x808000, 0x008000, 0x008080, 0x000080, 0x800080, 0x808040, 0x004040, 0x0080FF, 0x004080, 0x8000FF, 0x804000,
        0xFFFFFF, 0xC0C0C0, 0xFF0000, 0xFFFF00, 0x00FF00, 0x00FFFF, 0x0000FF, 0xFF00FF, 0xFFFF80, 0x00FF80, 0x80FFFF, 0x8080FF, 0xFF0080, 0xFF8040,
    }.Select (rgb => new SKColor (0xFF000000 | rgb)).ToArray ();

    public static void Save (Stream stream, IReadOnlyList<SKColor> colors)
    {
        var data = new byte[24 + colors.Count * 4];
        var span = data.AsSpan ();

        Encoding.ASCII.GetBytes ("RIFF").CopyTo (data, 0);
        BinaryPrimitives.WriteInt32LittleEndian (span[4..], data.Length - 8);
        Encoding.ASCII.GetBytes ("PAL data").CopyTo (data, 8);
        BinaryPrimitives.WriteInt32LittleEndian (span[16..], 4 + colors.Count * 4);
        BinaryPrimitives.WriteInt16LittleEndian (span[20..], 0x0300);
        BinaryPrimitives.WriteInt16LittleEndian (span[22..], (short) colors.Count);

        for (var i = 0; i < colors.Count; i++) {
            data[24 + i * 4] = colors[i].Red;
            data[25 + i * 4] = colors[i].Green;
            data[26 + i * 4] = colors[i].Blue;
        }

        stream.Write (data);
    }

    /// <summary>Reads a palette file; colours it does not supply keep their default.</summary>
    /// <exception cref="InvalidDataException">The data is not a RIFF palette.</exception>
    public static SKColor[] Load (Stream stream)
    {
        var buffer = new MemoryStream ();
        stream.CopyTo (buffer);
        var data = buffer.ToArray ();

        if (data.Length < 24 || Encoding.ASCII.GetString (data, 0, 4) != "RIFF" || Encoding.ASCII.GetString (data, 8, 8) != "PAL data")
            throw new InvalidDataException ("This is not a palette file.");

        var count = BinaryPrimitives.ReadUInt16LittleEndian (data.AsSpan (22));
        var colors = Default ();

        for (var i = 0; i < Math.Min (count, (ushort) Count) && 27 + i * 4 < data.Length; i++)
            colors[i] = new SKColor (data[24 + i * 4], data[25 + i * 4], data[26 + i * 4]);

        return colors;
    }
}

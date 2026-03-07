namespace DotNetObd.Obd;

/// <summary>
/// Provides common decoding functions for OBD-II PID responses.
/// Includes single-byte, multi-byte, signed, floating-point, bitfield, and raw decoders.
/// </summary>
public static class ObdDecoders
{
    /// <summary>
    /// Returns the raw bytes without any decoding.
    /// Useful for manufacturer-specific PIDs or debugging.
    /// </summary>
    /// <param name="bytes">The raw bytes returned from the OBD response.</param>
    /// <returns>The input bytes unchanged.</returns>
    public static byte[] Raw(byte[] bytes)
    {
        return bytes;
    }

    /// <summary>
    /// Decodes a single-byte PID value.
    /// Formula: value = byte[0] * scale + offset
    /// </summary>
    /// <param name="bytes">The raw bytes from the OBD response (must be at least 1 byte).</param>
    /// <param name="scale">Scale factor to apply (default = 1).</param>
    /// <param name="offset">Offset to apply (default = 0).</param>
    /// <returns>The decoded integer value.</returns>
    public static int SingleByte(byte[] bytes, double scale = 1, int offset = 0)
    {
        if (bytes.Length < 1) throw new ArgumentException("Need at least 1 byte");
        return (int)(bytes[0] * scale) + offset;
    }

    /// <summary>
    /// Decodes a two-byte PID value.
    /// <code>
    /// value = ((byte[0] &lt;&lt; 8) + byte[1]) * scale + offset
    /// </code>
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 2 bytes).</param>
    /// <param name="scale">Scale factor (default = 1).</param>
    /// <param name="offset">Offset (default = 0).</param>
    /// <returns>The decoded integer value.</returns>
    public static int TwoBytes(byte[] bytes, double scale = 1, int offset = 0)
    {
        if (bytes.Length < 2) throw new ArgumentException("Need at least 2 bytes");
        return (int)(((bytes[0] << 8) + bytes[1]) * scale) + offset;
    }

    /// <summary>
    /// Decodes a multi-byte PID value (3–4 bytes).
    /// Combines all bytes, then applies scale and offset.
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 3 bytes).</param>
    /// <param name="scale">Scale factor (default = 1).</param>
    /// <param name="offset">Offset (default = 0).</param>
    /// <returns>The decoded integer value.</returns>
    public static int MultiByte(byte[] bytes, double scale = 1, int offset = 0)
    {
        if (bytes.Length < 3) throw new ArgumentException("Need at least 3 bytes");

        int value = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            value = (value << 8) + bytes[i];
        }

        return (int)(value * scale) + offset;
    }

    /// <summary>
    /// Extracts a value from a bitfield.
    /// Useful for flags or status bits within a byte.
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 1 byte).</param>
    /// <param name="mask">Bitmask to extract desired bits (e.g., 0x80).</param>
    /// <param name="shift">Right shift after masking to align the value (default = 0).</param>
    /// <returns>The extracted integer value from the bitfield.</returns>
    public static int Bitfield(byte[] bytes, int mask, int shift = 0)
    {
        if (bytes.Length < 1) throw new ArgumentException("Need at least 1 byte");
        int value = bytes[0] & mask;
        return value >> shift;
    }

    /// <summary>
    /// Decodes a signed single-byte PID value.
    /// Casts the first byte to sbyte (-128 to 127).
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 1 byte).</param>
    /// <returns>The decoded signed integer.</returns>
    public static int Signed(byte[] bytes)
    {
        if (bytes.Length < 1) throw new ArgumentException("Need at least 1 byte");
        return (sbyte)bytes[0];
    }

    /// <summary>
    /// Decodes a signed two-byte PID value.
    /// Casts the combined bytes to a short (-32768 to 32767).
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 2 bytes).</param>
    /// <returns>The decoded signed integer.</returns>
    public static int SignedTwoBytes(byte[] bytes)
    {
        if (bytes.Length < 2) throw new ArgumentException("Need at least 2 bytes");
        return (short)((bytes[0] << 8) + bytes[1]);
    }

    /// <summary>
    /// Decodes a single-byte floating-point PID value.
    /// Formula: value = byte[0] * scale + offset
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 1 byte).</param>
    /// <param name="scale">Scale factor (default = 1).</param>
    /// <param name="offset">Offset (default = 0).</param>
    /// <returns>The decoded float value.</returns>
    public static float Float(byte[] bytes, double scale = 1, double offset = 0)
    {
        if (bytes.Length < 1) throw new ArgumentException("Need at least 1 byte");
        return (float)(bytes[0] * scale + offset);
    }

    /// <summary>
    /// Decodes a two-byte floating-point PID value.
    /// <code>
    /// value = ((byte[0] &lt;&lt; 8) + byte[1]) * scale + offset
    /// </code>
    /// </summary>
    /// <param name="bytes">The raw bytes (must be at least 2 bytes).</param>
    /// <param name="scale">Scale factor (default = 1).</param>
    /// <param name="offset">Offset (default = 0).</param>
    /// <returns>The decoded float value.</returns>
    public static float FloatTwoBytes(byte[] bytes, double scale = 1, double offset = 0)
    {
        if (bytes.Length < 2) throw new ArgumentException("Need at least 2 bytes");
        int raw = (bytes[0] << 8) + bytes[1];
        return (float)(raw * scale + offset);
    }
}
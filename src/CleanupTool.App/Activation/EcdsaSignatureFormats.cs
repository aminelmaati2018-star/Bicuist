using System.Formats.Asn1;

namespace CleanupTool.Activation;

internal static class EcdsaSignatureFormats
{
    /// <summary>
    /// Node.js <c>crypto.sign</c> emits DER-encoded ECDSA signatures; .NET
    /// <see cref="System.Security.Cryptography.ECDsa.VerifyData"/> expects IEEE P1363.
    /// </summary>
    internal static byte[]? DerToP1363(ReadOnlySpan<byte> der, int coordinateSize = 32)
    {
        try
        {
            var reader = new AsnReader(der.ToArray(), AsnEncodingRules.DER);
            var sequence = reader.ReadSequence();
            var r = PadCoordinate(sequence.ReadIntegerBytes().Span, coordinateSize);
            var s = PadCoordinate(sequence.ReadIntegerBytes().Span, coordinateSize);
            if (sequence.HasData || reader.HasData)
                return null;

            var p1363 = new byte[coordinateSize * 2];
            r.CopyTo(p1363, 0);
            s.CopyTo(p1363, coordinateSize);
            return p1363;
        }
        catch
        {
            return null;
        }
    }

    private static byte[] PadCoordinate(ReadOnlySpan<byte> value, int size)
    {
        if (value.Length == size)
            return value.ToArray();

        if (value.Length > size)
            return value[^size..].ToArray();

        var padded = new byte[size];
        value.CopyTo(padded.AsSpan(size - value.Length));
        return padded;
    }
}

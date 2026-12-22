using System.Buffers.Binary;

namespace Alloy.Audio.Utils;

internal static class OggUtils {

    private const int PageHeaderSize = 27;
    private const int ChecksumOffset = 22;

    private static readonly uint[] ChecksumTable = CreateChecksumTable();

    // An ogg can also hold Opus, FLAC etc. Vorbis has its header at 28 and the channel count at 39
    internal static bool IsPlayableVorbis(byte[] data) => data.Length > 39 && data.AsSpan().StartsWith("OggS"u8) && data.AsSpan(28).StartsWith("\u0001vorbis"u8) && data[39] is 1 or 2;
    
    internal static bool IsIntact(byte[] data) {
        var rest = data.AsSpan();

        while (!rest.IsEmpty) {
            if (rest.Length < PageHeaderSize || !rest.StartsWith("OggS"u8)) {
                return false;
            }

            var segments = rest[PageHeaderSize - 1];
            var size = PageHeaderSize + segments;
            if (rest.Length < size) {
                return false;
            }

            foreach (var segmentSize in rest.Slice(PageHeaderSize, segments)) {
                size += segmentSize;
            }

            if (rest.Length < size || GetChecksum(rest[..size]) != BinaryPrimitives.ReadUInt32LittleEndian(rest[ChecksumOffset..])) {
                return false;
            }

            rest = rest[size..];
        }

        return true;
    }

    private static uint GetChecksum(ReadOnlySpan<byte> page) {
        var checksum = Update(0, page[..ChecksumOffset]);
        checksum = Update(checksum, [0, 0, 0, 0]); // the checksum itself counts as 0
        return Update(checksum, page[(ChecksumOffset + 4)..]);
    }

    private static uint Update(uint checksum, ReadOnlySpan<byte> data) {
        foreach (var value in data) {
            checksum = (checksum << 8) ^ ChecksumTable[(checksum >> 24) ^ value];
        }
        return checksum;
    }

    private static uint[] CreateChecksumTable() {
        var table = new uint[256];
        for (var i = 0u; i < table.Length; i++) {
            var value = i << 24;
            for (var bit = 0; bit < 8; bit++) {
                value = (value << 1) ^ (value >> 31) * 0x04C11DB7;
            }
            table[i] = value;
        }
        return table;
    }
}

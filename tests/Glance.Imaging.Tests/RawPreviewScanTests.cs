using System.Buffers.Binary;
using Glance.Imaging;

namespace Glance.Imaging.Tests;

public class RawPreviewScanTests
{
    [Fact]
    public void Picks_the_largest_embedded_jpeg_and_ignores_lossless_sensor_data()
    {
        byte[] thumbnail = Jpeg(0xC0, 100), preview = Jpeg(0xC0, 5000), sensor = Jpeg(0xC3, 20000);
        byte[] file = [.. new byte[64], .. thumbnail, .. new byte[32], .. preview, .. sensor, .. new byte[16]];

        Assert.Equal((64 + thumbnail.Length + 32, preview.Length), RawPreviewDecoder.FindLargestJpeg(file));
    }

    [Fact]
    public async Task Crafted_file_cannot_make_the_scan_quadratic()
    {
        // Thousands of JPEG starts whose first segment jumps to the same scan data, which never ends. Without the work limit
        // each start walks all of it: over 10^11 steps, minutes instead of milliseconds.
        const int starts = 60_000, tail = 16 << 20;
        var file = new byte[starts + 4 + tail];
        for (var i = 0; i + 6 <= starts; i += 6)
        {
            file[i] = 0xFF; file[i + 1] = 0xD8;
            file[i + 2] = 0xFF; file[i + 3] = 0xE0;
            BinaryPrimitives.WriteUInt16BigEndian(file.AsSpan(i + 4), (ushort)(starts - (i + 4)));
        }
        file[starts] = 0xFF; file[starts + 1] = 0xDA; file[starts + 3] = 2;

        var scan = Task.Run(() => RawPreviewDecoder.FindLargestJpeg(file), TestContext.Current.CancellationToken);

        Assert.Equal((0, 0), await scan.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
    }

    // SOI, start of frame, start of scan, entropy data, EOI: just what the scanner looks at.
    private static byte[] Jpeg(byte frameMarker, int entropyBytes) =>
        [0xFF, 0xD8, 0xFF, frameMarker, 0, 2, 0xFF, 0xDA, 0, 2, .. Enumerable.Repeat((byte)0x55, entropyBytes), 0xFF, 0xD9];
}

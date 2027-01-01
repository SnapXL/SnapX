// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.Infrastructure.Imaging;

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using FeatherQR;
using FeatherQR.SkiaSharp;
using SkiaSharp;
using Imaging = Meziantou.Framework.Imaging;

public static class ImageDependencySmokeTest
{
    private const string QrText = "https://snapx.sh";

    private const string HeicUrl = "https://heic.digital/download-sample/old-safe-wall.heic";
    private const string AvifUrl = "https://raw.githubusercontent.com/AOMediaCodec/av1-avif/master/testFiles/Netflix/avif/hdr_cosmos01650_cicp9-16-9_yuv420_limited_qp10.avif";
    private const string ExrUrl = "https://raw.githubusercontent.com/AcademySoftwareFoundation/openexr-images/main/MultiResolution/KernerEnvCube.exr";

    private const int ImageWidth = 640;
    private const int ImageHeight = 720;

    private static readonly HttpClient Http = new();
    private static readonly ActivitySource Activities = new("SnapX.ImageSmokeTest");

    /// <summary>
    /// Downloads external image samples and runs the imaging dependency checks.
    /// </summary>
    public static async Task<string> RunAsync(
        Action<string>? log = null,
        CancellationToken cancellationToken = default)
    {
        log ??= Console.WriteLine;

        var heic = await DownloadAsync("HEIC download", HeicUrl, log, cancellationToken)
            .ConfigureAwait(false);

        var avif = await DownloadAsync("AVIF download", AvifUrl, log, cancellationToken)
            .ConfigureAwait(false);

        var exr = await DownloadAsync("EXR download", ExrUrl, log, cancellationToken)
            .ConfigureAwait(false);

        return await RunAsync(heic, avif, exr, log, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Runs imaging dependency checks against the supplied image samples.
    /// </summary>
    public static async Task<string> RunAsync(
        ReadOnlyMemory<byte> heic,
        ReadOnlyMemory<byte> sampleAvif,
        ReadOnlyMemory<byte> sampleExr,
        Action<string>? log = null,
        CancellationToken cancellationToken = default)
    {
        log ??= Console.WriteLine;

        cancellationToken.ThrowIfCancellationRequested();

        log($"{RuntimeInformation.FrameworkDescription} on {RuntimeInformation.OSDescription} " +
            $"({RuntimeInformation.RuntimeIdentifier}, {Environment.ProcessorCount} CPUs)");

        using var large = RunStage("Generate", log, CreateSourceBitmap);
        using var bitmap = RunStage("Resize", log, () => Resize(large));
        Ensure(bitmap.Width == ImageWidth && bitmap.Height == ImageHeight, "Resized dimensions");
        // Must outlive "source", which points at this bitmap's pixels.
        using var source = WrapPixels(bitmap);

        var rgba = bitmap.Bytes;

        RunStage("QR", log, () =>
        {
            Ensure(
                QRCodeDecoder.TryDecode(bitmap, out var decodedText, out _) &&
                decodedText == QrText,
                "QR");

            return decodedText;
        });

        var jxl = await RunStageAsync("JXL", log, async () =>
        {
            using var output = new MemoryStream();

            await source.SaveAsync(output, new Imaging.Formats.JpegXlEncoder
            {
                Compression = Imaging.Formats.JpegXlCompression.Lossy,
                Effort = 3,
            }).ConfigureAwait(false);

            var encoded = output.ToArray();

            var decoded = DecodePixels(encoded);
            var error = MeanError(rgba, decoded);

            Ensure(error < 5, "JXL round trip");


            return encoded;
        }).ConfigureAwait(false);

        RunStage("HEIC decode", log, () =>
        {
            using var image = Imaging.Image.Load(heic.Span);

            Ensure(image.Width > 0 && image.Height > 0, "HEIC decode");

            return $"{image.Width}x{image.Height}, {image.PixelFormat}";
        });

        RunStage("HEIC metadata", log, () => ReadMetadata("HEIC", heic, log));

        var encodedHeic = RunStage("HEIC encode", log, () =>
        {
            using var output = new MemoryStream();

            source.Save(output, new Imaging.Formats.HeicEncoder
            {
                Compression = Imaging.Formats.HeicCompression.Lossy,
                ChromaSubsampling = Imaging.Formats.HeicChromaSubsampling.Ratio420,
                Quality = 90,
            });

            return output.ToArray();
        });

        RunStage("HEIC round trip", log, () =>
        {
            var decoded = DecodePixels(encodedHeic);

            var error = MeanError(rgba, decoded);

            Ensure(error < 5, "HEIC pixels");

            return string.Create(CultureInfo.InvariantCulture, $"mean channel error {error:F2}");
        });

        var avif = RunStage("AVIF encode", log, () =>
        {
            using var output = new MemoryStream();

            source.Save(output, new Imaging.Formats.AvifEncoder
            {
                Compression = Imaging.Formats.AvifCompression.Lossless,
            });

            return output.ToArray();
        });

        RunStage("AVIF decode", log, () =>
        {
            Ensure(DecodePixels(avif).AsSpan().SequenceEqual(rgba), "AVIF round trip");

            return "pixels match";
        });

        RunStage("AVIF metadata", log, () => ReadMetadata("AVIF", avif, log));

        RunStage("AVIF sample", log, () =>
        {
            using var image = Imaging.Image.Load(sampleAvif.Span);

            Ensure(image.Width > 0 && image.Height > 0, "AVIF sample");

            return $"{image.Width}x{image.Height}";
        });

        RunStage("EXR sample", log, () =>
        {
            using var image = Imaging.Image.Load(sampleExr.Span);

            Ensure(image.Width > 0 && image.Height > 0, "EXR sample");

            return $"{image.Width}x{image.Height}, {image.PixelFormat}";
        });

        await RunStageAsync("EXR round trip", log, async () =>
        {
            using var floatImage = source.CloneAs<Imaging.RgbaFloat>();
            using var output = new MemoryStream();

            await floatImage.SaveAsync(output, new Imaging.Formats.OpenExrEncoder
            {
                MetadataHandling = Imaging.Formats.MetadataHandling.DiscardUnsupported,
            }).ConfigureAwait(false);

            var encoded = output.ToArray();

            using var decoded = Imaging.Image.Load<Imaging.RgbaFloat>(encoded, options: null);

            Ensure(
                decoded.Width == bitmap.Width &&
                decoded.Height == bitmap.Height,
                "EXR dimensions");

            Ensure(decoded.Frames.Count > 0, "EXR frames");

            return $"{encoded.Length} bytes, {decoded.PixelFormat}";
        }).ConfigureAwait(false);

        RunStage("Metadata", log, () =>
        {
            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);

            return ReadMetadata("PNG", png.ToArray(), log);
        });

        log("Completed.");

        return string.Empty;
    }

    private static async Task<byte[]> DownloadAsync(
        string name,
        string url,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        return await RunStageAsync(name, log, async () =>
        {
            using var response = await Http.GetAsync(
                url,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync(cancellationToken)
                .ConfigureAwait(false);
        }).ConfigureAwait(false);
    }

    private static SKBitmap CreateSourceBitmap()
    {
        using var qr = SKBitmap.Decode(QRCodeImageBuilder.GetPngBytes(QrText))
            ?? throw new InvalidDataException("Unable to generate QR code.");

        // Drawn at twice the target size so the resize stage has work to do.
        var bitmap = new SKBitmap(
            ImageWidth * 2,
            ImageHeight * 2,
            SKColorType.Rgba8888,
            SKAlphaType.Unpremul);

        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
        };

        using var font = new SKFont(SKTypeface.Default, 64);

        canvas.Scale(2);
        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(qr, SKRect.Create(64, 32, 512, 512), SKSamplingOptions.Default);
        canvas.DrawText("SNAPX 2026", 130, 650, SKTextAlign.Left, font, paint);
        canvas.Flush();

        return bitmap;
    }

    // No copy: the returned image reads the bitmap's own pixel memory.
    private static unsafe Imaging.Image<Imaging.Rgba32> WrapPixels(SKBitmap bitmap) =>
        Imaging.Image.WrapMemory<Imaging.Rgba32>(
            (void*)bitmap.GetPixels(),
            bitmap.Width,
            bitmap.Height,
            bitmap.RowBytes);

    private static SKBitmap Resize(SKBitmap source) =>
        source.Resize(
            new SKImageInfo(ImageWidth, ImageHeight, source.ColorType, source.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
        ?? throw new InvalidOperationException("Resize failed.");

    // Decodes with Meziantou into tightly packed RGBA bytes.
    private static byte[] DecodePixels(byte[] encoded)
    {
        using var image = Imaging.Image.Load<Imaging.Rgba32>(encoded, options: null);

        Ensure(image.Width == ImageWidth && image.Height == ImageHeight, "Decoded dimensions");

        var pixels = new byte[image.Width * image.Height * 4];
        image.Frames[0].CopyPixelBytesTo(pixels);

        return pixels;
    }

    private static int ReadMetadata(
        string name,
        ReadOnlyMemory<byte> data,
        Action<string> log)
    {
        using var stream = new MemoryStream(data.ToArray(), writable: false);

        var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(stream);

        Ensure(directories.Count > 0, $"{name} metadata");

        var tags = directories
            .SelectMany(directory => directory.Tags.Select(tag => (directory.Name, Tag: tag)))
            .ToArray();

        var width = tags.FirstOrDefault(x =>
            x.Tag.Name.Equals("Image Width", StringComparison.OrdinalIgnoreCase));

        var height = tags.FirstOrDefault(x =>
            x.Tag.Name.Equals("Image Height", StringComparison.OrdinalIgnoreCase));

        var format = tags.FirstOrDefault(x =>
            x.Tag.Name.Equals("Detected File Type Name", StringComparison.OrdinalIgnoreCase));

        var profile = tags.FirstOrDefault(x =>
            x.Name.Equals("ICC Profile", StringComparison.OrdinalIgnoreCase) &&
            x.Tag.Name.Equals("Profile Description", StringComparison.OrdinalIgnoreCase));

        var profileDescription = profile.Tag?.Description;

        if (profileDescription is not null)
        {
            var start = profileDescription.IndexOf('(');
            var end = profileDescription.LastIndexOf(')');

            if (start >= 0 && end > start)
            {
                profileDescription = profileDescription[(start + 1)..end];
            }
        }
        else
        {
            var colorData = tags.FirstOrDefault(x =>
                x.Tag.Name.Equals("Color Data Format", StringComparison.OrdinalIgnoreCase));

            profileDescription = colorData.Tag?.Description switch
            {
                "nclx" => "NCLX color metadata",
                "prof" => "Embedded ICC profile",
                _ => "Not embedded",
            };
        }

        var dimensions = width.Tag is not null && height.Tag is not null
            ? $"{width.Tag.Description} × {height.Tag.Description}"
            : "Unknown";

        log($"  {name}: {dimensions} | {format.Tag?.Description ?? name} | Profile: {profileDescription}");

        return directories.Count;
    }

    private static double MeanError(ReadOnlySpan<byte> expected, ReadOnlySpan<byte> actual)
    {
        Ensure(expected.Length == actual.Length, "Buffer length");

        long total = 0;

        for (var i = 0; i < expected.Length; i++)
        {
            total += Math.Abs(expected[i] - actual[i]);
        }

        return (double)total / expected.Length;
    }

    private static T RunStage<T>(string name, Action<string> log, Func<T> action)
    {
        using var stage = new Stage(name, log);

        var result = action();

        stage.Complete();

        return result;
    }

    private static async Task<T> RunStageAsync<T>(
        string name,
        Action<string> log,
        Func<Task<T>> action)
    {
        using var stage = new Stage(name, log);

        var result = await action().ConfigureAwait(false);

        stage.Complete();

        return result;
    }

    private static void Ensure(bool condition, string stage)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"{stage} check failed.");
        }
    }

    private readonly record struct SkiaMemorySnapshot(
           long ResourceCacheBytes,
           long FontCacheBytes,
           int FontCacheEntries,
           long WorkingSetBytes,
           long PrivateMemoryBytes)
    {
        public static SkiaMemorySnapshot Capture()
        {
            using var process = Process.GetCurrentProcess();

            process.Refresh();

            return new SkiaMemorySnapshot(
                SKGraphics.GetResourceCacheTotalBytesUsed(),
                SKGraphics.GetFontCacheUsed(),
                SKGraphics.GetFontCacheCountUsed(),
                process.WorkingSet64,
                process.PrivateMemorySize64);
        }
    }

    private sealed class Stage(string name, Action<string> log) : IDisposable
    {
        private readonly Activity? activity = Activities.StartActivity(name);
        private readonly long started = Stopwatch.GetTimestamp();
        private readonly long allocated = GC.GetTotalAllocatedBytes();
        private readonly SkiaMemorySnapshot initial = SkiaMemorySnapshot.Capture();
        private bool completed;

        public void Complete(string detail = "completed")
        {
            completed = true;
            activity?.SetStatus(ActivityStatusCode.Ok);
            Write("OK", detail);
        }

        public void Dispose()
        {
            if (!completed)
            {
                activity?.SetStatus(ActivityStatusCode.Error);
                Write("FAILED", "see exception");
            }

            activity?.Dispose();
        }

        private void Write(string status, string detail)
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var allocatedMiB = (GC.GetTotalAllocatedBytes() - allocated) / 1048576d;
            var final = SkiaMemorySnapshot.Capture();

            var message = $"[{name}] {status} {elapsed:F1} ms | Managed: {allocatedMiB:F1} MiB | Skia: {FormatDelta(final.ResourceCacheBytes, initial.ResourceCacheBytes)} | Working set: {FormatDelta(final.WorkingSetBytes, initial.WorkingSetBytes)}";
            log(message);
        }

        private static string FormatDelta(long current, long previous)
        {
            var delta = (current - previous) / 1048576d;

            return string.Create(
                CultureInfo.InvariantCulture,
                $"{current / 1048576d:F1} MiB ({delta:+0.0;-0.0;0.0} MiB)");
        }
    }
}

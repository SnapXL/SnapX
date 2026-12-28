// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.Infrastructure.Imaging;

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using FeatherQR;
using FeatherQR.SkiaSharp;
using Sdcb.SimdCodecs.Heif;
using Sdcb.SimdCodecs.Qoi;
using Sdcb.SimdCodecs.Tiff;
using SkiaSharp;
using Imaging = Meziantou.Framework.Imaging;
using SimdPixelFormat = Sdcb.SimdCodecs.Abstractions.PixelFormat;

public static class ImageDependencySmokeTest
{
    private const string QrText = "https://snapx.sh";

    private const string HeicUrl = "https://heic.digital/download-sample/old-safe-wall.heic";
    private const string AvifUrl = "https://raw.githubusercontent.com/AOMediaCodec/av1-avif/master/testFiles/Netflix/avif/hdr_cosmos01650_cicp9-16-9_yuv420_limited_qp10.avif";
    private const string ExrUrl = "https://d4.tfdl.net/public/2026-12-25/2c643234-7d16-4438-a053-6c06a2b7aab0/1411cj.exr";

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

        var source = RunStage("Generate", log, CreateSourcePng);
        var png = RunStage("Resize", log, () => ResizePng(source, cancellationToken));

        using var bitmap = RunStage("Skia decode", log, () =>
            SKBitmap.Decode(png) ?? throw new InvalidDataException("Unable to decode generated PNG."));

        Ensure(bitmap.Width == ImageWidth && bitmap.Height == ImageHeight, "Generated PNG dimensions");

        var rgba = bitmap.Bytes;

        RunStage("QR", log, () =>
        {
            Ensure(
                QRCodeDecoder.TryDecode(bitmap, out var decodedText, out _) &&
                decodedText == QrText,
                "QR");

            return decodedText;
        });

        var qoi = RunStage("QOI", log, () =>
        {
            var encoded = QoiEncoder.Encode(
                rgba,
                bitmap.Width,
                bitmap.Height,
                SimdPixelFormat.Rgba32);

            var decoded = new byte[rgba.Length];

            QoiDecoder.DecodeTo(encoded, decoded, SimdPixelFormat.Rgba32);

            Ensure(decoded.AsSpan().SequenceEqual(rgba), "QOI round trip");

            return encoded;
        });

        var jxl = await RunStageAsync("JXL", log, async () =>
        {
            using var image = Imaging.Image.Load(png);
            using var output = new MemoryStream();

            await image.SaveAsync(output, new Imaging.Formats.JpegXlEncoder
            {
                Compression = Imaging.Formats.JpegXlCompression.Lossless,
                Effort = 3,
            }).ConfigureAwait(false);

            var encoded = output.ToArray();

            using var decoded = Imaging.Image.Load(encoded);
            using var decodedOutput = new MemoryStream();

            decoded.Save(decodedOutput, new Imaging.Formats.PngEncoder());

            using var decodedBitmap = SKBitmap.Decode(decodedOutput.ToArray());

            Ensure(
                decodedBitmap is not null &&
                decodedBitmap.Bytes.AsSpan().SequenceEqual(rgba),
                "JXL round trip");

            return encoded;
        }).ConfigureAwait(false);

        var tiff = await RunStageAsync("TIFF", log, () =>
            CheckTiffAsync(rgba, bitmap.Width, bitmap.Height, cancellationToken))
            .ConfigureAwait(false);

        RunStage("HEIC decode", log, () =>
        {
            using var image = HeifDecoder.Decode(heic.Span);

            Ensure(image.Width > 0 && !image.Rgba.IsEmpty, "HEIC decode");

            return $"{image.Width}x{image.Height}, {image.BitDepth}-bit";
        });

        RunStage("HEIC metadata", log, () => ReadMetadata("HEIC", heic, log));

        var encodedHeic = RunStage("HEIC encode", log, () =>
        {
            using var image = Imaging.Image.Load(png);
            using var output = new MemoryStream();

            image.Save(output, new Imaging.Formats.HeicEncoder
            {
                Compression = Imaging.Formats.HeicCompression.Lossy,
                ChromaSubsampling = Imaging.Formats.HeicChromaSubsampling.Ratio420,
                Quality = 90,
            });

            return output.ToArray();
        });

        RunStage("HEIC round trip", log, () =>
        {
            using var decoded = HeifDecoder.Decode(encodedHeic);

            Ensure(
                decoded.Width == bitmap.Width && decoded.Height == bitmap.Height,
                "HEIC dimensions");

            var error = MeanError(rgba, decoded.Rgba);

            Ensure(error < 5, "HEIC pixels");

            return string.Create(CultureInfo.InvariantCulture, $"mean channel error {error:F2}");
        });

        var avif = RunStage("AVIF encode", log, () =>
        {
            using var image = Imaging.Image.Load(png);
            using var output = new MemoryStream();

            image.Save(output, new Imaging.Formats.AvifEncoder
            {
                Compression = Imaging.Formats.AvifCompression.Lossless,
            });

            return output.ToArray();
        });

        RunStage("AVIF decode", log, () =>
        {
            using var image = Imaging.Image.Load(avif);
            using var output = new MemoryStream();

            image.Save(output, new Imaging.Formats.PngEncoder());

            using var decoded = SKBitmap.Decode(output.ToArray());

            Ensure(
                decoded is not null &&
                decoded.Bytes.AsSpan().SequenceEqual(rgba),
                "AVIF round trip");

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
            using var image = Imaging.Image.Load(png);
            using var floatImage = image.CloneAs<Imaging.RgbaFloat>();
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

        RunStage("Metadata", log, () => ReadMetadata("PNG", png, log));

        log(
            $"Completed: QOI {qoi.Length} bytes, JXL {jxl.Length} bytes, " +
            $"TIFF {tiff.Length} bytes, HEIC {encodedHeic.Length} bytes, " +
            $"AVIF {avif.Length} bytes.");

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

    private static byte[] CreateSourcePng()
    {
        using var qr = SKBitmap.Decode(QRCodeImageBuilder.GetPngBytes(QrText))
            ?? throw new InvalidDataException("Unable to generate QR code.");

        using var bitmap = new SKBitmap(
            ImageWidth,
            ImageHeight,
            SKColorType.Rgba8888,
            SKAlphaType.Unpremul);

        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
        };

        using var font = new SKFont(SKTypeface.Default, 64);

        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(qr, SKRect.Create(64, 32, 512, 512), SKSamplingOptions.Default);
        canvas.DrawText("SNAPX 2026", 130, 650, SKTextAlign.Left, font, paint);
        canvas.Flush();

        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        return encoded?.ToArray()
            ?? throw new InvalidDataException("Unable to encode generated PNG.");
    }

    private static byte[] ResizePng(byte[] source, CancellationToken cancellationToken)
    {
        using var image = Imaging.Image.Load(source);

        Imaging.ImageProcessingExtensions.Resize(
            image,
            new Imaging.ResizeOptions(ImageWidth, ImageHeight),
            cancellationToken);

        using var output = new MemoryStream();

        image.Save(output, new Imaging.Formats.PngEncoder());

        return output.ToArray();
    }

    private static async Task<byte[]> CheckTiffAsync(
        byte[] rgba,
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        var options = new TiffPageOptions
        {
            SamplesPerPixel = 4,
            ExtraSamples = TiffExtraSamples.UnassociatedAlpha,
        };

        using var output = new MemoryStream();

        var writer = TiffWriter.Create(output);

        await using (writer.ConfigureAwait(false))
        {
            await writer.AddPageAsync(
                new PixelSource(rgba, width, height, options),
                options,
                cancellationToken).ConfigureAwait(false);
        }

        var encoded = output.ToArray();
        var decoded = TiffReader.ReadPage(encoded, cancellationToken: cancellationToken);

        Ensure(
            decoded.Width == width && decoded.Height == height,
            "TIFF dimensions");

        return encoded;
    }

    private static int ReadMetadata(
        string name,
        ReadOnlyMemory<byte> data,
        Action<string> log)
    {
        using var stream = new MemoryStream(data.ToArray(), writable: false);

        var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(stream);

        Ensure(directories.Count > 0, $"{name} metadata");

        foreach (var directory in directories)
        {
            foreach (var tag in directory.Tags)
            {
                log($"  {directory.Name} / {tag.Name}: {tag.Description}");
            }

            foreach (var error in directory.Errors)
            {
                log($"  {directory.Name} error: {error}");
            }
        }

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

    private sealed class Stage(string name, Action<string> log) : IDisposable
    {
        private readonly Activity? activity = Activities.StartActivity(name);
        private readonly long started = Stopwatch.GetTimestamp();
        private readonly long allocated = GC.GetTotalAllocatedBytes();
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

            log(string.Create(
                CultureInfo.InvariantCulture,
                $"[{name}] {status} {elapsed:F1} ms, {allocatedMiB:F1} MiB allocated: {detail}"));
        }
    }
}

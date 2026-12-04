using FinalProjectCaptivePortalNabooTeam.Contracts;
using ImageMagick;

namespace FinalProjectCaptivePortalNabooTeam.Services;

internal sealed record AdImageInfo(string Extension, string ContentType, int Width, int Height);

internal static class AdImageInspector
{
    // Guard the decoder against disproportionate work from compressed animations.
    private const int MaxFrames = 256;
    private const long MaxDecodedPixels = 64_000_000;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static AdImageInfo? Inspect(byte[] content)
    {
        // PNG and GIF are provisional. Confirm GIF and whether JPEG is in scope.
        var format = DetectFormat(content);
        if (format == MagickFormat.Unknown)
        {
            return null;
        }

        try
        {
            using var frames = new MagickImageCollection();
            var warned = false;
            frames.Warning += (_, _) => warned = true;
            var settings = new MagickReadSettings { Format = format, FrameCount = MaxFrames + 1 };
            frames.Ping(content, settings);
            if (warned || frames.Count == 0 || frames.Count > MaxFrames)
            {
                return null;
            }

            var width = Math.Max(frames[0].Width, frames[0].Page.Width);
            var height = Math.Max(frames[0].Height, frames[0].Page.Height);
            long decodedPixels = (long)width * height * frames.Count;
            foreach (var frame in frames)
            {
                if (Math.Max(frame.Width, frame.Page.Width) > PortalContract.AdUploadRules.MaxAdDimension ||
                    Math.Max(frame.Height, frame.Page.Height) > PortalContract.AdUploadRules.MaxAdDimension)
                {
                    return null;
                }

                decodedPixels += (long)frame.Width * frame.Height;
            }

            if (decodedPixels > MaxDecodedPixels)
            {
                return null;
            }

            var frameCount = frames.Count;
            frames.Read(content, settings);
            if (warned || frames.Count != frameCount)
            {
                return null;
            }

            return format == MagickFormat.Png
                ? new AdImageInfo(".png", "image/png", (int)width, (int)height)
                : new AdImageInfo(".gif", "image/gif", (int)width, (int)height);
        }
        catch (MagickException)
        {
            return null;
        }
    }

    private static MagickFormat DetectFormat(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(PngSignature))
        {
            return MagickFormat.Png;
        }

        return content.StartsWith("GIF87a"u8) || content.StartsWith("GIF89a"u8)
            ? MagickFormat.Gif
            : MagickFormat.Unknown;
    }
}

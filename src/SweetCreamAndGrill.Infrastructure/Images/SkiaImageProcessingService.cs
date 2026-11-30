using System.Buffers.Binary;
using SkiaSharp;
using SweetCreamAndGrill.Application.Features.Images;
using SweetCreamAndGrill.Application.Features.Menus;

namespace SweetCreamAndGrill.Infrastructure.Images;

internal sealed class SkiaImageProcessingService(ImageStorageSettings settings) : IImageProcessingService
{
    private readonly SemaphoreSlim slots = new(2);
    private static Exception Invalid() => CatalogueRules.Invalid("file","Supply a valid, non-animated JPEG, PNG or WebP within the configured limits.");
    private static bool AnimatedPng(ReadOnlySpan<byte> bytes)
    {
        for (int i = 8; i <= bytes.Length - 12;)
        {
            uint size = BinaryPrimitives.ReadUInt32BigEndian(bytes[i..]);
            if (size > bytes.Length - i - 12) throw Invalid();
            if (bytes.Slice(i+4,4).SequenceEqual("acTL"u8)) return true;
            i += 12 + (int)size;
        }
        return false;
    }
    public async Task<ProcessedImage> ProcessAsync(Stream input,string extension,ImageUse use,CancellationToken ct)
    {
        var format = extension.ToLowerInvariant() switch { ".jpeg" or ".jpg" => "jpeg", ".png" => "png", ".webp" => "webp", _ => "" };
        if (!settings.AllowedImageFormats.Contains(format)) throw Invalid();
        await slots.WaitAsync(ct);
        try
        {
            using var buffer = new MemoryStream();
            byte[] chunk = new byte[65536]; int n;
            while ((n = await input.ReadAsync(chunk,ct)) > 0)
            {
                if (buffer.Length + n > settings.MaxUploadSizeMb * 1048576L) throw Invalid();
                buffer.Write(chunk,0,n);
            }
            if (buffer.Length == 0 || (format == "png" && AnimatedPng(buffer.GetBuffer().AsSpan(0,(int)buffer.Length)))) throw Invalid();
            if (format == "webp" && buffer.Length >= 21 && buffer.GetBuffer().AsSpan(12,4).SequenceEqual("VP8X"u8) && (buffer.GetBuffer()[20] & 2) != 0) throw Invalid();
            buffer.Position = 0;
            using var codec = SKCodec.Create(buffer) ?? throw Invalid();
            var info = codec.Info;
            if (codec.EncodedFormat.ToString().ToLowerInvariant() != format || info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > settings.MaximumDecodedPixels || codec.FrameCount > 1) throw Invalid();
            using var source = new SKBitmap(info.Width,info.Height,SKColorType.Rgba8888,SKAlphaType.Premul);
            if (source.GetPixels() == IntPtr.Zero || codec.GetPixels(source.Info,source.GetPixels()) != SKCodecResult.Success) throw Invalid();
            var origin = (int)codec.EncodedOrigin;
            var transpose = origin >= 5;
            int width = transpose ? info.Height : info.Width, height = transpose ? info.Width : info.Height;
            (byte[] Bytes,int W,int H) Encode(int maxWidth,int maxHeight)
            {
                ct.ThrowIfCancellationRequested();
                double scale = Math.Min(1,Math.Min((double)maxWidth/width,(double)maxHeight/height));
                int w = Math.Max(1,(int)Math.Round(width*scale)), h = Math.Max(1,(int)Math.Round(height*scale));
                using var output = new SKBitmap(w,h,SKColorType.Rgba8888,SKAlphaType.Premul);
                using (var canvas = new SKCanvas(output))
                {
                    canvas.Clear(SKColors.Transparent); canvas.Scale((float)w/width,(float)h/height);
                    switch (origin)
                    {
                        case 2: canvas.Translate(width,0); canvas.Scale(-1,1); break;
                        case 3: canvas.Translate(width,height); canvas.RotateDegrees(180); break;
                        case 4: canvas.Translate(0,height); canvas.Scale(1,-1); break;
                        case 5: canvas.RotateDegrees(90); canvas.Scale(1,-1); break;
                        case 6: canvas.Translate(width,0); canvas.RotateDegrees(90); break;
                        case 7: canvas.Translate(width,height); canvas.RotateDegrees(90); canvas.Scale(-1,1); break;
                        case 8: canvas.Translate(0,height); canvas.RotateDegrees(-90); break;
                    }
                    using var pixels = SKImage.FromBitmap(source);
                    canvas.DrawImage(pixels,0,0,new SKSamplingOptions(SKFilterMode.Linear));
                }
                using var rendered = SKImage.FromBitmap(output);
                using var encoded = rendered.Encode(SKEncodedImageFormat.Webp,settings.WebPQuality) ?? throw Invalid();
                return (encoded.ToArray(),w,h);
            }
            var main = use switch { ImageUse.Product => Encode(settings.ProductImageMaxWidth,settings.ProductImageMaxHeight), ImageUse.Category => Encode(settings.CategoryImageMaxWidth,settings.CategoryImageMaxHeight), ImageUse.Logo => Encode(settings.LogoMaxWidth,settings.LogoMaxHeight), _ => Encode(settings.BannerMaxWidth,settings.BannerMaxHeight) };
            return new(main.Bytes,use == ImageUse.Product ? Encode(settings.ThumbnailWidth,settings.ThumbnailHeight).Bytes : null,main.W,main.H);
        }
        finally { slots.Release(); }
    }
}
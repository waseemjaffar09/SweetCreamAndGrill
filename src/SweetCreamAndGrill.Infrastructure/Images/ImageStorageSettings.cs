using System.Text.RegularExpressions;

namespace SweetCreamAndGrill.Infrastructure.Images;

public sealed class ImageStorageSettings
{
    public string StorageProvider { get; set; } = "Local";
    public string RootPath { get; set; } = "SweetCreamAndGrill/images";
    public string PublicBaseUrl { get; set; } = "/api/media";
    public int MaxUploadSizeMb { get; set; } = 10;
    public string[] AllowedImageFormats { get; set; } = ["jpeg","png","webp"];
    public int WebPQuality { get; set; } = 80;
    public int ProductImageMaxWidth { get; set; } = 1200;
    public int ProductImageMaxHeight { get; set; } = 1200;
    public int ThumbnailWidth { get; set; } = 400;
    public int ThumbnailHeight { get; set; } = 400;
    public int CategoryImageMaxWidth { get; set; } = 800;
    public int CategoryImageMaxHeight { get; set; } = 800;
    public int LogoMaxWidth { get; set; } = 512;
    public int LogoMaxHeight { get; set; } = 512;
    public int BannerMaxWidth { get; set; } = 1920;
    public int BannerMaxHeight { get; set; } = 800;
    public int MaximumDecodedPixels { get; set; } = 25_000_000;
    public void Validate()
    {
        int[] dimensions = [ProductImageMaxWidth,ProductImageMaxHeight,ThumbnailWidth,ThumbnailHeight,CategoryImageMaxWidth,CategoryImageMaxHeight,LogoMaxWidth,LogoMaxHeight,BannerMaxWidth,BannerMaxHeight];
        if (StorageProvider != "Local" || string.IsNullOrWhiteSpace(RootPath) || !Regex.IsMatch(PublicBaseUrl,@"\A/api/[a-z0-9-]+(?:/[a-z0-9-]+)*\z") || MaxUploadSizeMb is < 1 or > 32 || MaximumDecodedPixels is < 1 or > 50_000_000 || WebPQuality is < 1 or > 100 || dimensions.Any(d => d is < 1 or > 4096) || AllowedImageFormats is not { Length: > 0 } || AllowedImageFormats.Any(f => f is not ("jpeg" or "png" or "webp"))) throw new InvalidOperationException("Invalid ImageStorage configuration.");
    }
}
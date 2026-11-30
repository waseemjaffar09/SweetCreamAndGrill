namespace SweetCreamAndGrill.Application.Features.Images;

public enum ImageUse { Product, Category, Logo, Banner }
public sealed record ImageTarget(ImageUse Use, Guid? ParentId = null, Guid? ImageId = null);
public sealed record ProcessedImage(byte[] Main, byte[]? Thumbnail, int Width, int Height);
public sealed record StoredImage(string ImageUrl, string? ThumbnailUrl, int Width, int Height, int FileSize, string ContentType);
public sealed record UploadedImage(Guid Id, StoredImage Image);
public interface IImageProcessingService
{
    Task<ProcessedImage> ProcessAsync(Stream input, string extension, ImageUse use, CancellationToken ct);
}
public interface IImageStorageService
{
    Task<StoredImage> SaveAsync(ProcessedImage image, CancellationToken ct);
    Stream? Open(string reference);
    bool Exists(string reference);
    string? Thumbnail(string? reference);
    bool Owns(string? reference);
    void Delete(string reference);
}
public interface IImageManagementService
{
    Task<UploadedImage> UploadAsync(ImageTarget target, Stream input, string extension, string? altText, int? order, bool? primary, CancellationToken ct);
    Task RemoveAsync(ImageTarget target, CancellationToken ct);
}
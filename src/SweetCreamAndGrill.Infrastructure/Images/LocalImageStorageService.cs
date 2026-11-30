using System.Text.RegularExpressions;
using SweetCreamAndGrill.Application.Features.Images;

namespace SweetCreamAndGrill.Infrastructure.Images;

internal sealed class LocalImageStorageService(ImageStorageSettings settings) : IImageStorageService
{
    private readonly string root = Path.GetFullPath(settings.RootPath, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    private string? Name(string? reference)
    {
        var prefix = settings.PublicBaseUrl + "/";
        if (reference == null || !reference.StartsWith(prefix,StringComparison.Ordinal)) return null;
        var name = reference[prefix.Length..];
        return Regex.IsMatch(name,@"\A[0-9a-f]{32}-(?:product|category|logo|banner)(?:-thumb)?\.webp\z") ? name : null;
    }
    private string SafePath(string name)
    {
        var path = Path.Combine(root,name);
        for (DirectoryInfo? d = new(root); d != null; d = d.Parent)
            if (d.Exists && d.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Managed image directory contains a link.");
        if (new FileInfo(path).LinkTarget != null) throw new IOException("Managed image is a link.");
        return path;
    }
    public bool Owns(string? reference) => Name(reference) != null;
    public bool Exists(string reference) => Name(reference) is {} name && File.Exists(SafePath(name));
    public string? Thumbnail(string? reference) => Name(reference)?.EndsWith("-product.webp",StringComparison.Ordinal) == true ? reference![..^5] + "-thumb.webp" : null;
    public Stream? Open(string reference)
    {
        if (Name(reference) is not {} name) return null;
        try { return File.OpenRead(SafePath(name)); } catch (FileNotFoundException) { return null; } catch (DirectoryNotFoundException) { return null; }
    }
    public async Task<StoredImage> SaveAsync(ProcessedImage image, CancellationToken ct)
    {
        var name = Guid.NewGuid().ToString("N") + (image.Thumbnail == null ? "-category.webp" : "-product.webp");
        var url = settings.PublicBaseUrl + "/" + name;
        var thumb = Thumbnail(url);
        var path = SafePath(name);
        Directory.CreateDirectory(root);
        async Task Write(string file, byte[] bytes)
        {
            await using var stream = new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true);
            try { await stream.WriteAsync(bytes,ct); } catch { await stream.DisposeAsync(); File.Delete(file); throw; }
        }
        await Write(path,image.Main);
        try { if (thumb != null) await Write(SafePath(Name(thumb)!),image.Thumbnail!); }
        catch { File.Delete(path); throw; }
        return new(url,thumb,image.Width,image.Height,image.Main.Length,"image/webp");
    }
    public void Delete(string reference)
    {
        if (Name(reference) is {} name) File.Delete(SafePath(name));
    }
}
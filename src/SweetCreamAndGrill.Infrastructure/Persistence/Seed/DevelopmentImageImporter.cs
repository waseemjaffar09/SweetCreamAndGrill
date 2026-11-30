using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualBasic.FileIO;
using SweetCreamAndGrill.Application.Features.Images;
using SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Seed;

public sealed class DevelopmentImageImporter(ApplicationDbContext db, IImageManagementService management, IHostEnvironment env, IConfiguration config, IImageStorageService storage)
{
    public async Task Run(string mode,CancellationToken ct)
    {
        if(!env.IsDevelopment() || !string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),"Development",StringComparison.OrdinalIgnoreCase) || mode is not ("inspect" or "apply")) throw new InvalidOperationException("Development inspect/apply only.");
        var apply=mode=="apply";var conn=db.Database.GetDbConnection();
        var catalogue=(CatalogueService)management;
        Console.WriteLine($"Image target: {conn.DataSource} / {conn.Database}; operation: {mode}");
        if(apply && (!config.GetValue<bool>("confirm-isolated-development") || !string.Equals(conn.DataSource,config["confirm-server"],StringComparison.OrdinalIgnoreCase) || !string.Equals(conn.Database,config["confirm-database"],StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Confirm the isolated development target before writing.");
        string root=Path.GetFullPath(config["images-root"]??Path.Combine(env.ContentRootPath,"..","..","DevelopmentImages"));
        var locations=await db.Restaurants.AsNoTracking().Select(r=>new {r.Id,r.Slug,r.BannerImageUrl}).Take(2).ToListAsync(ct);
        if(locations.Count!=1 || locations[0].Slug!="sweet-cream-and-grill") throw new InvalidOperationException("Expected exactly the demo restaurant.");
        var location=locations[0];
        await using(var tx=await db.Database.BeginTransactionAsync(ct)){
            var receipt=await new SeedLedger(db).Read(ct);
            if(receipt?.Restaurant!=location.Id) throw new InvalidOperationException("Cannot establish Step 16A ownership of this restaurant.");
        }
        var products=await (from p in db.Products.AsNoTracking() join c in db.Categories on p.CategoryId equals c.Id join m in db.Menus on c.MenuId equals m.Id where m.RestaurantId==location.Id && !p.IsArchived select new {p.Id,p.Name,p.Slug}).ToListAsync(ct);
        Console.WriteLine($"Products queried: {products.Count}");
        using var csv=new TextFieldParser(Path.Combine(root,"manifest.csv")); csv.SetDelimiters(","); csv.HasFieldsEnclosedInQuotes=true;
        if(string.Join(',',csv.ReadFields()??[])!="Product,ProposedSlug,RelativePath,Status,NativeCropResolution,Notes") throw new InvalidDataException("Unexpected manifest header.");
        var rows=new List<string[]>();var slugs=new HashSet<string>(StringComparer.Ordinal);
        while(!csv.EndOfData){var row=csv.ReadFields();if(row is not {Length:6} || !Regex.IsMatch(row[1],"^[a-z0-9]+(-[a-z0-9]+)*$") || !slugs.Add(row[1]))throw new InvalidDataException("Invalid or duplicate manifest row.");rows.Add(row);}
        var associated=0;
        foreach(var row in rows){
            var slug=row[1];void Report(string status)=>Console.WriteLine($"{slug}: {status}");
            var matches=products.Where(p=>p.Slug==slug && p.Name==row[0]).ToList();
            if(matches.Count!=1 || products.Count(p=>p.Slug==slug)!=1){Report("unmatched or ambiguous");continue;}
            if(row[3]!="READY_DEMO"){Report("missing/not ready");continue;}
            if(row[5]!="Illustrative match"){Report("held for owner review: "+row[5]);continue;}
            if(row[2]!=$"products/{slug}.webp")throw new InvalidDataException("Unexpected asset path for "+slug);
            var path=Path.Combine(root,row[2]);if(!File.Exists(path)){Report("missing file");continue;}
            var p=matches.Single();var marker=$"Development placeholder for {p.Name}; not a product photograph";
            var images=await db.ProductImages.AsNoTracking().Where(i=>i.ProductId==p.Id).ToListAsync(ct);
            var alt=$"Illustrative development image of {p.Name}";
            if(images.Count!=1 || !images[0].IsActive || !images[0].IsPrimary || images[0].AltText!=marker || !storage.Owns(images[0].ImageUrl)){Report(images.Count==1 && images[0].AltText==alt?"already imported":"preserved: not a single identified seed placeholder");continue;}
            if(!apply){Report("eligible");continue;}
            var old=images[0];await using var stream=File.OpenRead(path);
            var saved=await catalogue.UploadDevelopmentImageAsync(new(ImageUse.Product,p.Id,old.Id),stream,alt,async r=>{
                if(r!=location.Id || await db.ProductImages.CountAsync(i=>i.ProductId==p.Id,ct)!=1 || !await db.ProductImages.AnyAsync(i=>i.Id==old.Id && i.ImageUrl==old.ImageUrl && i.IsPrimary && i.IsActive && i.AltText==marker,ct)) throw new InvalidOperationException("Image changed during import; stopped.");
            },ct);
            if(!storage.Exists(saved.Image.ImageUrl) || saved.Image.ThumbnailUrl is not {} thumb || !storage.Exists(thumb))throw new IOException("Managed image or thumbnail missing after upload.");
            associated++;Report($"imported {saved.Image.ImageUrl} / {thumb}");
        }
        foreach(var extra in products.Where(p=>!slugs.Contains(p.Slug)))Console.WriteLine($"Not in manifest: {extra.Slug}");
        Console.WriteLine($"Product images associated this run: {associated}");
        if(!string.IsNullOrEmpty(location.BannerImageUrl)){Console.WriteLine("Banner preserved");return;}
        var banners=Directory.GetFiles(root,"restaurant-banner.webp",System.IO.SearchOption.AllDirectories);
        if(banners.Length!=1){Console.WriteLine("Banner missing or ambiguous");return;}
        if(!apply){Console.WriteLine("Banner eligible");return;}
        await using var banner=File.OpenRead(banners[0]);
        var result=await catalogue.UploadDevelopmentImageAsync(new(ImageUse.Banner),banner,null,async r=>{
            if(r!=location.Id || !await db.Restaurants.AnyAsync(x=>x.Id==r && (x.BannerImageUrl==null || x.BannerImageUrl==""),ct))throw new InvalidOperationException("Banner changed during import; stopped.");
        },ct);
        Console.WriteLine($"Banner: {result.Image.ImageUrl}; stored: {storage.Exists(result.Image.ImageUrl)}");
    }
}

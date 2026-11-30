using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Features.Images;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Entities.Delivery;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;
using SweetCreamAndGrill.Infrastructure.Identity;
using SkiaSharp;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Seed;

public sealed class DevelopmentDataSeeder(ApplicationDbContext db, IConfiguration config, IHostEnvironment env, TimeProvider clock,
    IdentityProvisioner identity, IImageProcessingService processor, IImageStorageService storage, ILogger<DevelopmentDataSeeder> log)
{
    // Parent-first; removal verifies ALL snapshots and dependencies before deleting in reverse order.
    private static readonly Type[] Types = [typeof(Restaurant),typeof(RestaurantSettings),typeof(OpeningHour),typeof(Menu),typeof(Category),typeof(Product),typeof(ProductVariant),typeof(ModifierGroup),typeof(ModifierOption),typeof(ProductModifierGroup),typeof(Allergen),typeof(ProductImage),typeof(DeliveryZone),typeof(DeliveryZonePostcode),typeof(DeliveryCharge),typeof(Offer),typeof(Coupon)];
    public async Task RunAsync(string operation,string server,string database,CancellationToken ct)
    {
        if(!env.IsDevelopment() || !string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),"Development",StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Development environment required.");
        if(operation is not ("inspect" or "apply" or "remove")) throw new InvalidOperationException("Expected inspect, apply or remove.");
        var connection=db.Database.GetDbConnection();
        log.LogInformation("Configured development seed target: {Server} / {Database}",connection.DataSource,connection.Database);
        if(operation!="inspect" && (!config.GetValue<bool>("DevelopmentSeed:Enabled") || !string.Equals(server,connection.DataSource,StringComparison.OrdinalIgnoreCase) || !string.Equals(database,connection.Database,StringComparison.OrdinalIgnoreCase) || !config.GetValue<bool>("confirm-isolated-development"))) throw new InvalidOperationException("Explicit enablement, exact target and isolated-development confirmation required.");
        await db.Database.OpenConnectionAsync(ct);
        var pending=(await db.Database.GetPendingMigrationsAsync(ct)).ToArray();
        if(pending.Length!=0) throw new InvalidOperationException("Pending migrations; no seed writes: "+string.Join(", ",pending));
        if(operation=="inspect") {log.LogInformation("Schema current; restaurant count {Count}",await db.Restaurants.CountAsync(ct));return;}
        var period=config.GetValue("DevelopmentSeed:OfferDays",90);
        if(period is <1 or >365) throw new InvalidOperationException("OfferDays must be 1–365.");
        var ledger=new SeedLedger(db);
        var tables=Types.Select(t=>db.Model.FindEntityType(t)!).Select(t=>SeedLedger.Quote(t.GetSchema()??"dbo")+"."+SeedLedger.Quote(t.GetTableName()!)).ToArray();
        StoredImage? created=null; bool committing=false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        try {
            await ledger.Scalar("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='SCG.DevelopmentSeed',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=5000; IF @r<0 THROW 51000,'Cannot acquire seed lock',1;",ct);
            var receipt=await ledger.Read(ct);
            if(receipt!=null) {
                if(await db.Restaurants.AnyAsync(r=>r.Id!=receipt.Restaurant,ct) || !await db.Restaurants.AnyAsync(r=>r.Id==receipt.Restaurant,ct)) throw new InvalidOperationException("Restaurant ownership conflict; not adopting or replacing existing rows.");
                if(operation=="apply") {
                    foreach(var (table,snapshot) in receipt.Tables) log.LogInformation("{Table}: inserted 0; previously seeded {Count}; skipped whole manifest (no updates or repairs)",table,snapshot.Count);
                    return;
                }
                if(receipt.Tables.Keys.Except(tables).Any() || !receipt.Tables.ContainsKey(tables[0])) throw new InvalidOperationException("Unrecognized ownership receipt.");
                foreach(var (table,snapshot) in receipt.Tables) if(await ledger.SnapshotOf(table,ct)!=snapshot) throw new InvalidOperationException($"{table} changed; refusing removal.");
                // Include inbound foreign keys from outside the EF model (including cascading links).
                foreach(var table in receipt.Tables.Keys) {
                    var dependants=await ledger.Scalar("SELECT STRING_AGG(CONVERT(nvarchar(max),t),N'|') FROM (SELECT DISTINCT QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id))+N'.'+QUOTENAME(OBJECT_NAME(parent_object_id)) AS t FROM sys.foreign_keys WHERE referenced_object_id=OBJECT_ID(@payload)) d",ct,table) as string;
                    foreach(var child in (dependants??"").Split('|',StringSplitOptions.RemoveEmptyEntries).Except(receipt.Tables.Keys)) {
                        if(!System.Text.RegularExpressions.Regex.IsMatch(child,@"^\[\w+\]\.\[\w+\]$")) throw new InvalidOperationException("Unknown dependency; refusing removal.");
                        if((long)(await ledger.Scalar($"SELECT COUNT_BIG(*) FROM {child} WITH (TABLOCKX,HOLDLOCK)",ct))! != 0) throw new InvalidOperationException($"Dependent data in {child}; refusing removal.");
                    }
                }
                // Refuse history, caches, dependent rows, or non-seed images, even where FK deletes would cascade.
                foreach(var t in db.Model.GetEntityTypes().Where(t=>t.GetSchema() is not (null or "dbo" or "identity")).Select(t=>SeedLedger.Quote(t.GetSchema()!)+"."+SeedLedger.Quote(t.GetTableName()!)).Distinct().Except(receipt.Tables.Keys)) {
                    if(t==tables[10]) continue; // existing allergen reference list is never deleted
                    if((long)(await ledger.Scalar($"SELECT COUNT_BIG(*) FROM {t} WITH (TABLOCKX,HOLDLOCK)",ct))! !=0) throw new InvalidOperationException($"Non-seed data in {t}; refusing removal.");
                }
                foreach(var table in tables.Reverse().Where(receipt.Tables.ContainsKey)) foreach(var id in await ledger.Ids(table,ct)) await db.Database.ExecuteSqlRawAsync($"DELETE FROM {table} WHERE [Id] = @id",[new Microsoft.Data.SqlClient.SqlParameter("@id",id)],ct);
                await ledger.Drop(ct);await tx.CommitAsync(ct);log.LogInformation("Verified seed rows removed; immutable managed files retained for offline reconciliation.");return;
            }
            if(operation=="remove") throw new InvalidOperationException("No ownership receipt; refusing removal.");
            if(!string.IsNullOrWhiteSpace(config["Restaurant:Id"])) throw new InvalidOperationException("Existing location selector; refusing to provision a new location.");
            var owned=new List<string>();
            foreach(var t in tables) {
                long count=(long)(await ledger.Scalar($"SELECT COUNT_BIG(*) FROM {t} WITH (TABLOCKX,HOLDLOCK)",ct))!;
                if(t==tables[10] && count>0){ log.LogInformation("Preserving {Count} existing allergen rows",count);continue; }
                if(count!=0) throw new InvalidOperationException($"Existing rows in {t}; refusing to adopt operational data.");
                owned.Add(t);
            }
            await identity.EnsureRolesAsync(ct);
            var now=clock.GetUtcNow();var restaurant=new Restaurant("Sweet Cream & Grill","sweet-cream-and-grill",now,"Freshly prepared burgers, pizzas, desserts and milkshakes.",address:new Address("Development placeholder – not a trading address",null,"Demo Town",null,"RM6 1AA","GB"));
            db.Add(restaurant);var idRestaurant=restaurant.Id;
            var settings=new RestaurantSettings(idRestaurant,now);settings.ConfigureScheduledOrdering(true,7,now);settings.ConfigurePaymentMethods(false,true,now);settings.UpdateMinimumOrderAmount(10m,now);settings.UpdateEstimatedPreparationTime(20,now);settings.StartAcceptingOrders(now);db.Add(settings);
            foreach(var day in Enum.GetValues<DayOfWeek>())db.Add(OpeningHour.Open(idRestaurant,day,new(12,0),new(day is DayOfWeek.Friday or DayOfWeek.Saturday?2:23,0)));
            var products=DemoCatalogue.Add(db,idRestaurant,now);
            if(owned.Contains(tables[10])) foreach(var name in new[]{"Cereals containing gluten","Crustaceans","Eggs","Fish","Peanuts","Soybeans","Milk","Nuts","Celery","Mustard","Sesame","Sulphur dioxide and sulphites","Lupin","Molluscs"}) db.Add(new Allergen(name,name switch {"Cereals containing gluten"=>"GLUTEN","Sulphur dioxide and sulphites"=>"SULPHITES",_=>name.ToUpperInvariant()}));
            if(config.GetValue("DevelopmentSeed:IncludeImages",true)) {
                created=await Placeholder(ct);foreach(var p in products) db.Add(new ProductImage(p.Id,created.ImageUrl,$"Development placeholder for {p.Name}; not a product photograph",isPrimary:true));
            }
            void Zone(string name,decimal fee,decimal minimum,decimal threshold,int minutes,params string[] districts){var z=new DeliveryZone(idRestaurant,name,minimum,minutes,now);db.Add(z);foreach(var d in districts)db.Add(new DeliveryZonePostcode(z.Id,d));db.Add(new DeliveryCharge(z.Id,fee,threshold));}
            Zone("Local",1.99m,10m,25m,25,"RM6","RM7");Zone("Extended",2.99m,15m,35m,35,"RM8","RM9");Zone("Outer",3.99m,20m,45m,45,"RM10","RM11");
            void Promo(string name,string code,DiscountType discount,decimal value,decimal minimum){var offer=new Offer(idRestaurant,name,OfferType.OrderDiscount,discount,value,minimum,now,now.AddDays(period),now,"Development demonstration only.");offer.ConfigureActivation(OfferType.OrderDiscount,false,true,now);db.Add(offer);db.Add(new Coupon(offer.Id,code,now,100));}
            Promo("10% Off Your Order","DEMO10",DiscountType.Percentage,10,15);Promo("£5 Off Your Order","DEMO5",DiscountType.FixedAmount,5,25);
            await db.SaveChangesAsync(ct);
            Dictionary<string,SeedLedger.Snapshot> manifest=[];foreach(var t in owned)manifest.Add(t,await ledger.SnapshotOf(t,ct));
            await ledger.Write(new(idRestaurant,manifest),ct);committing=true;await tx.CommitAsync(ct);
            foreach(var (t,s) in manifest)log.LogInformation("{Table}: inserted {Count}, skipped 0",t,s.Count);
        } catch { if(created!=null && !committing){storage.Delete(created.ImageUrl);if(created.ThumbnailUrl!=null)storage.Delete(created.ThumbnailUrl);}throw; }
    }
    private async Task<StoredImage> Placeholder(CancellationToken ct)
    {
        using var bitmap=new SKBitmap(640,400);using var canvas=new SKCanvas(bitmap);canvas.Clear(new SKColor(255,245,249));
        using var paint=new SKPaint{Color=new SKColor(196,45,121),IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeWidth=8};canvas.DrawCircle(320,200,112,paint);canvas.DrawCircle(320,200,84,paint);
        using var image=SKImage.FromBitmap(bitmap);using var data=image.Encode(SKEncodedImageFormat.Png,100);using var stream=data.AsStream();return await storage.SaveAsync(await processor.ProcessAsync(stream,".png",ImageUse.Product,ct),ct);
    }
}

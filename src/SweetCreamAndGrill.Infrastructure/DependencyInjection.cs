using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SweetCreamAndGrill.Infrastructure.Persistence;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;
using SweetCreamAndGrill.Infrastructure.Images;
using SweetCreamAndGrill.Application.Features.Images;

namespace SweetCreamAndGrill.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = GetRequiredConnectionString(configuration);

        services.AddDbContext<ApplicationDbContext>(options => ConfigureDbContext(options, connectionString));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<Persistence.Seed.DevelopmentDataSeeder>();
        services.AddScoped<Persistence.Seed.DevelopmentImageImporter>();
        services.AddSingleton(new RestaurantLimits(Math.Clamp(configuration.GetValue("Restaurant:MaxPreparationMinutes", 1440), 1, 10080)));
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<RestaurantService>();
        services.AddScoped<RestaurantAvailabilityService>();
        services.AddScoped<CatalogueService>();
        services.AddScoped<Application.Features.Delivery.IDeliveryZones>(p => p.GetRequiredService<CatalogueService>());
        services.AddScoped<Application.Features.Delivery.IDeliveryResolver>(p => p.GetRequiredService<CatalogueService>());
        services.AddScoped<Application.Features.Delivery.DeliveryEligibilityService>();
        services.AddScoped<BasketService>();
        services.AddScoped<Application.Features.Cart.ICartService>(p => p.GetRequiredService<BasketService>());
        services.AddScoped<Persistence.Checkout.CustomerOrders>();
        services.AddScoped<Application.Features.Orders.IOrderManagement,Persistence.Orders.OrderManagement>();
        services.AddScoped<Application.Features.Notifications.INotificationQueue,Persistence.Orders.NotificationQueue>();
        var stripe = configuration.GetSection("Stripe").Get<Payments.StripeSettings>() ?? new();
        stripe.Validate(); services.AddSingleton(stripe);
        services.AddHttpClient<Application.Features.Payments.IPaymentGateway,Payments.StripePaymentGateway>(client => client.Timeout=TimeSpan.FromSeconds(stripe.Enabled ? stripe.RequestTimeoutSeconds : 15));
        services.AddScoped<Application.Features.Payments.IPaymentOperations,Payments.PaymentReconciliationService>();
        services.AddScoped<Application.Features.Orders.ICustomerOrders>(p => p.GetRequiredService<Persistence.Checkout.CustomerOrders>());
        services.AddScoped<Application.Features.Checkout.ICheckoutService,Persistence.Checkout.CheckoutService>();
        services.AddScoped<Application.Features.Cart.CartPricingService>();
        services.AddScoped<Application.Features.Cart.ICartCatalogue>(p => p.GetRequiredService<PublicCatalogue>());
        services.AddScoped<Application.Features.Promotions.IPromotionService>(p => p.GetRequiredService<CatalogueService>());
        services.AddSingleton(new Application.Features.Cart.CartLimits(Math.Clamp(configuration.GetValue("Cart:GuestDays",7),1,90),Math.Clamp(configuration.GetValue("Cart:CustomerDays",30),1,365),Math.Clamp(configuration.GetValue("Cart:LineQuantity",20),1,1000),Math.Clamp(configuration.GetValue("Cart:Lines",50),1,200),Math.Clamp(configuration.GetValue("Cart:TotalQuantity",100),1,1000)));
        var imageSettings = configuration.GetSection("ImageStorage").Get<ImageStorageSettings>() ?? new();
        imageSettings.Validate();
        services.AddSingleton(imageSettings);
        services.AddSingleton<IImageStorageService,LocalImageStorageService>();
        services.AddSingleton<IImageProcessingService,SkiaImageProcessingService>();
        services.AddScoped<IImageManagementService>(p => p.GetRequiredService<CatalogueService>());
        services.AddScoped<ICatalogueSchedules>(p => p.GetRequiredService<CatalogueService>());
        services.AddScoped<ICatalogueService>(p => p.GetRequiredService<CatalogueService>());
        services.AddScoped<IModifierManagement>(p => p.GetRequiredService<CatalogueService>());
        services.AddSingleton(new CustomizationLimits(Math.Clamp(configuration.GetValue("Customization:MaxQuantity", 99), 1, 1000), Math.Clamp(configuration.GetValue("Customization:MaxInstructionsLength", 1000), 0, 1000)));
        services.AddScoped<ProductCustomizationValidator>();
        services.AddScoped<PublicCatalogue>();
        services.AddScoped<IPublicCatalogue>(p => p.GetRequiredService<PublicCatalogue>());
        services.AddScoped<ICatalogueAvailabilityService>(p => p.GetRequiredService<PublicCatalogue>());

        return services;
    }

    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "dbo");
        });
    }

    internal static string GetRequiredConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{ConnectionStringName}' is not configured. " +
                "Set it with 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<connection string>\" " +
                "--project src/SweetCreamAndGrill.API' or the environment variable 'ConnectionStrings__DefaultConnection'. " +
                "See README.md for examples.");
        }

        if (configuration.GetValue<bool>("SQL_TUNNEL_ENABLED"))
        {
            SqlConnectionStringBuilder sql;
            try { sql = new SqlConnectionStringBuilder(connectionString); }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                throw new InvalidOperationException("Invalid SQL tunnel connection string syntax.");
            }

            if (!string.Equals(sql.DataSource, "tcp:127.0.0.1,14330", StringComparison.OrdinalIgnoreCase) ||
                !string.IsNullOrEmpty(sql.FailoverPartner) || !sql.Encrypt.Equals(SqlConnectionEncryptOption.Strict) ||
                sql.TrustServerCertificate || sql.ServerCertificate != "/etc/secrets/sqlserver.pem")
                throw new InvalidOperationException("SQL tunnel mode requires the private loopback endpoint, strict encryption and the mounted SQL Server certificate pin.");
        }

        return connectionString;
    }
}

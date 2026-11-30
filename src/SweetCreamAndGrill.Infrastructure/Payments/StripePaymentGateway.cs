using Stripe;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Application.Features.Menus;

namespace SweetCreamAndGrill.Infrastructure.Payments;

internal sealed class StripeSettings
{
    public bool Enabled { get; set; }
    public string SecretKey { get; set; } = "";
    public string PublishableKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";
    public int PaymentSessionExpirationMinutes { get; set; } = 15;
    public int RequestTimeoutSeconds { get; set; } = 15;
    public void Validate()
    {
        if (Enabled && (!SecretKey.StartsWith("sk_test_",StringComparison.Ordinal) || !PublishableKey.StartsWith("pk_test_",StringComparison.Ordinal) || !WebhookSecret.StartsWith("whsec_",StringComparison.Ordinal) || SecretKey.Length < 20 || PublishableKey.Length < 20 || WebhookSecret.Length < 20 || RequestTimeoutSeconds is < 1 or > 60 || PaymentSessionExpirationMinutes is < 1 or > 60)) throw new InvalidOperationException("Configure Stripe sandbox credentials and valid timeout settings.");
    }
}
internal sealed class StripePaymentGateway(StripeSettings settings,HttpClient http) : IPaymentGateway
{
    private StripeClient Client() => settings.Enabled ? new StripeClient(settings.SecretKey,httpClient:new SystemNetHttpClient(http,maxNetworkRetries:0)) : throw new ConflictException("Online payments are disabled.");
    private static IntentEvidence Map(PaymentIntent i) => new(i.Id,i.Status,i.Amount,i.AmountReceived,i.Currency,i.Livemode,i.Metadata,i.ClientSecret);
    private static RefundEvidence Map(Stripe.Refund r) => new(r.Id,r.PaymentIntentId,r.Status,r.Amount,r.Currency,r.Metadata);
    private static async Task<T> Call<T>(Func<Task<T>> run) { try { return await run(); } catch (StripeException) { throw new ConflictException("Provider state is unconfirmed. Reconcile this operation before retrying."); } }
    public Task<IntentEvidence> CreatePaymentIntentAsync(IntentCommand c,CancellationToken ct) => Call(async () => Map(await new PaymentIntentService(Client()).CreateAsync(new() { Amount=c.Amount,Currency="gbp",CaptureMethod="automatic",PaymentMethodTypes=["card"],Metadata=new() { ["restaurant"]=c.Restaurant.ToString(),["order"]=c.Order.ToString(),["payment"]=c.Payment.ToString() } },new() { IdempotencyKey=$"scg-intent-{c.Payment:N}" },ct)));
    public Task<IntentEvidence> RetrievePaymentIntentAsync(string id,CancellationToken ct) => Call(async () => Map(await new PaymentIntentService(Client()).GetAsync(id,cancellationToken:ct)));
    public Task<IntentEvidence> CancelPaymentIntentAsync(string id,Guid payment,CancellationToken ct) => Call(async () => Map(await new PaymentIntentService(Client()).CancelAsync(id,requestOptions:new() { IdempotencyKey=$"scg-cancel-{payment:N}" },cancellationToken:ct)));
    public Task<RefundEvidence> CreateRefundAsync(string intent,Guid refund,long amount,CancellationToken ct) => Call(async () => Map(await new RefundService(Client()).CreateAsync(new() { PaymentIntent=intent,Amount=amount,Metadata=new() { ["refund"]=refund.ToString() } },new() { IdempotencyKey=$"scg-refund-{refund:N}" },ct)));
    public Task<RefundEvidence> RetrieveRefundAsync(string id,CancellationToken ct) => Call(async () => Map(await new RefundService(Client()).GetAsync(id,cancellationToken:ct)));
    public GatewayEvent Verify(string body,string signature)
    {
        if (!settings.Enabled) throw new ConflictException("Online payments are disabled.");
        Event ev;
        try { ev=EventUtility.ConstructEvent(body,signature,settings.WebhookSecret); } catch (Exception ex) when (ex is StripeException or Newtonsoft.Json.JsonException or FormatException) { throw CatalogueRules.Invalid("signature","Invalid or incompatible Stripe event."); }
        if (ev.Livemode || !string.IsNullOrEmpty(ev.Account)) throw CatalogueRules.Invalid("environment","Unexpected Stripe environment or account.");
        return ev.Data.Object switch { PaymentIntent i => new(ev.Id,ev.Type,i.Id,null,Guid.TryParse(i.Metadata.GetValueOrDefault("payment"),out var p) ? p : null), Stripe.Refund r => new(ev.Id,ev.Type,r.Id,r.PaymentIntentId,Guid.TryParse(r.Metadata.GetValueOrDefault("refund"),out var f) ? f : null), Charge c => new(ev.Id,ev.Type,c.Id,c.PaymentIntentId,null), _ => new(ev.Id,ev.Type,"",null,null) };
    }
}
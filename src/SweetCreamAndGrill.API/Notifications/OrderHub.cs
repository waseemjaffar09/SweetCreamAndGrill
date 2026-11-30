using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.SignalR;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Notifications;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;

namespace SweetCreamAndGrill.API.Notifications;

public sealed class TrackingTickets(IDataProtectionProvider provider,TimeProvider clock)
{
    private readonly IDataProtector protector=provider.CreateProtector("SCG.GuestTracking.v1");
    private sealed record Grant(Guid Order,string Proof,DateTimeOffset Expires);
    public string Issue(Guid order,string guest)=>protector.Protect(JsonSerializer.Serialize(new Grant(order,guest,clock.GetUtcNow().AddMinutes(1))));
    internal string? Read(Guid order,string? ticket) { if(ticket is not {Length:>0 and <=2048})return null;try {var g=JsonSerializer.Deserialize<Grant>(protector.Unprotect(ticket));return g?.Order==order && g.Expires>clock.GetUtcNow()?g.Proof:null;} catch(Exception e) when(e is CryptographicException or JsonException or FormatException){return null;} }
}
[AllowAnonymous]
public sealed class OrderHub(IAuthService auth,IAuthorizationService authorization,IRestaurantRepository restaurant,ICustomerOrders orders,TrackingTickets tickets,ILogger<OrderHub> log):Hub
{
    internal static string Operations(Guid r)=>$"restaurant:{r:N}:orders";
    internal static string Tracking(Guid o)=>$"order:{o:N}:tracking";
    public override Task OnConnectedAsync()
    {
        var connection=Context;var http=connection.GetHttpContext();
        if(http?.Request.IsHttps!=true || http.Request.Query.ContainsKey("access_token") || http.Request.Headers.ContainsKey("Authorization") && connection.User?.Identity?.IsAuthenticated!=true) {connection.Abort();return Task.CompletedTask;}
        connection.Items["lease"]=new Timer(_=>connection.Abort(),null,TimeSpan.FromMinutes(1),Timeout.InfiniteTimeSpan);return base.OnConnectedAsync();
    }
    public override Task OnDisconnectedAsync(Exception? exception){if(Context.Items["lease"] is Timer timer)timer.Dispose();return base.OnDisconnectedAsync(exception);}
    private async Task<UserProfileResponse?> Profile() {var u=Context.User; if(u?.Identity?.IsAuthenticated!=true || !Guid.TryParse(u.FindFirstValue("sub"),out var id)||!Guid.TryParse(u.FindFirstValue("sid"),out var sid)||!await auth.SessionActiveAsync(id,sid,Context.ConnectionAborted))return null;return await auth.GetCurrentUserAsync(id,Context.ConnectionAborted);}
    private HubException Denied(){log.LogWarning("Denied order tracking subscription on connection {ConnectionId}",Context.ConnectionId);return new HubException("Subscription unavailable.");}
    public async Task SubscribeToRestaurantOrders(){if(await Profile() is not {IsActive:true} p || !p.Roles.Any(r=>r==Roles.Admin||r==Roles.Staff) || !(await authorization.AuthorizeAsync(Context.User!,Permissions.ManageOrders)).Succeeded)throw Denied();var r=await restaurant.LocationAsync(false,Context.ConnectionAborted);await Groups.AddToGroupAsync(Context.ConnectionId,Operations(r.Id),Context.ConnectionAborted);}
    public async Task SubscribeToOrder(Guid orderId,string? ticket){string? proof=null;if(Context.User?.Identity?.IsAuthenticated==true){if(await Profile() is not {IsActive:true})throw Denied();}else if((proof=tickets.Read(orderId,ticket))==null)throw Denied();try{await orders.Status(orderId,proof,Context.ConnectionAborted);}catch(Application.Common.Exceptions.NotFoundException){throw Denied();}await Groups.AddToGroupAsync(Context.ConnectionId,Tracking(orderId),Context.ConnectionAborted);}
    public Task UnsubscribeFromOrder(Guid orderId)=>Groups.RemoveFromGroupAsync(Context.ConnectionId,Tracking(orderId),Context.ConnectionAborted);
}
internal sealed class HubPublisher(IHubContext<OrderHub> hub):IOrderPublisher
{
    public Task Publish(Guid restaurant,OrderEvent notice,CancellationToken ct)=>hub.Clients.Groups([OrderHub.Operations(restaurant),OrderHub.Tracking(notice.OrderId)]).SendAsync(notice.EventType,notice,ct);
}
internal sealed class OrderDispatcher(IServiceScopeFactory scopes,IConfiguration config,ILogger<OrderDispatcher> log):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken){var interval=Math.Clamp(config.GetValue("Notifications:PollSeconds",5),1,300);var batch=Math.Clamp(config.GetValue("Notifications:BatchSize",25),1,100);var limit=Math.Clamp(config.GetValue("Notifications:MaxAttempts",8),1,30);while(!stoppingToken.IsCancellationRequested){try{await using var scope=scopes.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<INotificationQueue>().Dispatch(batch,limit,stoppingToken);}catch(Exception e) when(!stoppingToken.IsCancellationRequested){log.LogWarning("Notification polling unavailable ({FailureType})",e.GetType().Name);}await Task.Delay(TimeSpan.FromSeconds(interval),stoppingToken);}}
}
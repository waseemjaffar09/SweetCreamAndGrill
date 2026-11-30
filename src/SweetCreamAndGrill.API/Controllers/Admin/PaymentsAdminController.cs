using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/admin"),Authorize(Policy="ManagePayments"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None),EnableRateLimiting("auth")]
public sealed class PaymentsAdminController(IPaymentOperations payments,IAntiforgery csrf,IConfiguration config) : ControllerBase
{
    [HttpGet("payments")] public Task<PaymentView[]> List(CancellationToken ct,string? orderNumber=null,PaymentMethod? method=null,PaymentStatus? status=null,RefundStatus? refundStatus=null,DateTimeOffset? from=null,DateTimeOffset? to=null,int page=1,int pageSize=20)=>payments.List(orderNumber,method,status,refundStatus,from,to,page,pageSize,ct);
    [HttpGet("payments/{id:guid}")] public Task<PaymentView> Detail(Guid id,CancellationToken ct)=>payments.Detail(id,false,ct);
    [HttpGet("payments/{id:guid}/balance")] public Task<PaymentBalance> Balance(Guid id,CancellationToken ct)=>payments.Balance(id,ct);
    [HttpGet("payments/{id:guid}/refunds")] public Task<RefundView[]> Refunds(Guid id,CancellationToken ct)=>payments.Refunds(id,ct);
    [HttpGet("refunds/{id:guid}")] public Task<RefundView> GetRefund(Guid id,CancellationToken ct)=>payments.Refund(id,false,ct);
    [HttpPost("payments/{id:guid}/refunds")] public async Task<IActionResult> CreateRefund(Guid id,RefundInput input,[FromHeader(Name="Idempotency-Key")]string key,CancellationToken ct)=>await BasketRequestGuard.RejectAsync(this,csrf,config) ?? Ok(await payments.CreateRefund(id,input,key,ct));
    [HttpPost("payments/{id:guid}/reconcile")] public async Task<IActionResult> Reconcile(Guid id,CancellationToken ct)=>await BasketRequestGuard.RejectAsync(this,csrf,config) ?? Ok(await payments.Detail(id,true,ct));
    [HttpPost("refunds/{id:guid}/reconcile")] public async Task<IActionResult> ReconcileRefund(Guid id,CancellationToken ct)=>await BasketRequestGuard.RejectAsync(this,csrf,config) ?? Ok(await payments.Refund(id,true,ct));
}
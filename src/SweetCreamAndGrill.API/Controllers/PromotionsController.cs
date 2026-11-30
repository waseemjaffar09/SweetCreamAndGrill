using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Promotions;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),AllowAnonymous,Route("api/v{version:apiVersion}/offers")]
public sealed class OffersController(IPromotionService service) : ControllerBase
{
    [HttpGet] public Task<PublicOffer[]> Get(CancellationToken ct) => service.Public(ct);
}

[ApiController,ApiVersion("1.0"),Authorize(Policy=Permissions.ManageOffers),Route("api/v{version:apiVersion}/admin")]
public sealed class PromotionsController(IPromotionService service) : ControllerBase
{
    private async Task<IActionResult> Done(Task operation) { await operation; return NoContent(); }
    private async Task<IActionResult> Added(Task<Guid> operation) { var id = await operation; return Created($"{Request.Path}/{id}",new {id}); }
    [HttpGet("offers")] public Task<Page<AdminOffer>> Offers([FromQuery] PromotionFilter filter,CancellationToken ct) => service.Offers(null,filter,ct);
    [HttpGet("offers/{id:guid}")] public async Task<AdminOffer> Offer(Guid id,CancellationToken ct) => (await service.Offers(id,new(),ct)).Items.SingleOrDefault() ?? throw new NotFoundException("Offer",id);
    [HttpPost("offers")] public Task<IActionResult> Add(OfferInput input,CancellationToken ct) => Added(service.Offer(null,input,null,ct));
    [HttpPut("offers/{id:guid}")] public Task<IActionResult> Edit(Guid id,OfferInput input,DateTimeOffset revision,CancellationToken ct) => Done(service.Offer(id,input,revision,ct));
    [HttpPatch("offers/{id:guid}/status")] public Task<IActionResult> OfferStatus(Guid id,StatusRequest input,CancellationToken ct) => Done(service.Status(id,false,input.IsActive,ct));
    [HttpGet("offers/{id:guid}/products")] public Task<Guid[]> Products(Guid id,CancellationToken ct) => service.Eligible(id,ct);
    [HttpPut("offers/{id:guid}/products")] public Task<IActionResult> Products(Guid id,[FromBody,MaxLength(500)] Guid[] ids,CancellationToken ct) => Done(service.ReplaceEligible(id,ids,ct));
    [HttpGet("coupons")] public Task<Page<AdminCoupon>> Coupons([FromQuery] PromotionFilter filter,CancellationToken ct) => service.Coupons(null,filter,ct);
    [HttpGet("coupons/{id:guid}")] public async Task<AdminCoupon> Coupon(Guid id,CancellationToken ct) => (await service.Coupons(id,new(),ct)).Items.SingleOrDefault() ?? throw new NotFoundException("Coupon",id);
    [HttpPost("coupons")] public Task<IActionResult> AddCoupon(CouponInput input,CancellationToken ct) => Added(service.Coupon(null,input,null,ct));
    [HttpPut("coupons/{id:guid}")] public Task<IActionResult> EditCoupon(Guid id,CouponInput input,DateTimeOffset revision,CancellationToken ct) => Done(service.Coupon(id,input,revision,ct));
    [HttpPatch("coupons/{id:guid}/status")] public Task<IActionResult> CouponStatus(Guid id,StatusRequest input,CancellationToken ct) => Done(service.Status(id,true,input.IsActive,ct));
}
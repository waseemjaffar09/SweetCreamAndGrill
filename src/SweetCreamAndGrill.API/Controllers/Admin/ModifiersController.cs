using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController, ApiVersion("1.0"), Authorize(Policy = Permissions.ManageMenu), Route("api/v{version:apiVersion}/admin")]
public sealed class ModifiersController(IModifierManagement management) : ControllerBase
{
    private async Task<IActionResult> Done(Task operation) { await operation; return NoContent(); }
    private IActionResult Added(Guid id) => Created($"{Request.Path}/{id}", new { id });

    [HttpGet("modifier-groups")]
    public Task<Page<GroupDto>> Groups([MaxLength(120)] string? search, bool? isActive, ModifierSelectionType? selectionType, CancellationToken ct, [Range(1,1000000)] int page = 1, [Range(1,100)] int pageSize = 25) => management.Groups(null,search,isActive,selectionType,page,pageSize,ct);
    [HttpGet("modifier-groups/{id:guid}")]
    public async Task<GroupDto> Group(Guid id,CancellationToken ct) => (await management.Groups(id,null,null,null,1,1,ct)).Items.SingleOrDefault() ?? throw new NotFoundException("Modifier group",id);
    [HttpPost("modifier-groups")]
    public async Task<IActionResult> Create(GroupInput input,CancellationToken ct) => Added(await management.SaveGroup(null,input,null,ct));
    [HttpPut("modifier-groups/{id:guid}")]
    public Task<IActionResult> Update(Guid id, GroupInput input, DateTimeOffset revision,CancellationToken ct) => Done(management.SaveGroup(id,input,revision,ct));
    [HttpPatch("modifier-groups/{id:guid}/status")]
    public Task<IActionResult> GroupStatus(Guid id, StatusRequest input,CancellationToken ct) => Done(management.GroupStatus(id,input.IsActive,ct));
    [HttpGet("modifier-groups/{id:guid}/products")]
    public Task<LinkDto[]> Products(Guid id,CancellationToken ct) => management.Links(null,id,ct);
    [HttpPut("modifier-groups/reorder")]
    public Task<IActionResult> ReorderGroups(ReorderRequest input,CancellationToken ct) => Done(management.Sort(null,null,input,ct));

    [HttpGet("modifier-groups/{groupId:guid}/options")]
    public Task<OptionDto[]> Options(Guid groupId,CancellationToken ct) => management.Options(groupId,ct);
    [HttpGet("modifier-groups/{groupId:guid}/options/{optionId:guid}")]
    public async Task<OptionDto> Option(Guid groupId,Guid optionId,CancellationToken ct) => (await management.Options(groupId,ct)).SingleOrDefault(o => o.Id == optionId) ?? throw new NotFoundException("Modifier option",optionId);
    [HttpPost("modifier-groups/{groupId:guid}/options")]
    public async Task<IActionResult> CreateOption(Guid groupId,OptionInput input,CancellationToken ct) => Added(await management.SaveOption(groupId,null,input,null,ct));
    [HttpPut("modifier-groups/{groupId:guid}/options/{optionId:guid}")]
    public Task<IActionResult> UpdateOption(Guid groupId,Guid optionId,OptionInput input,DateTimeOffset revision,CancellationToken ct) => Done(management.SaveOption(groupId,optionId,input,revision,ct));
    [HttpPatch("modifier-groups/{groupId:guid}/options/{optionId:guid}/status")]
    public Task<IActionResult> OptionStatus(Guid groupId,Guid optionId,StatusRequest input,CancellationToken ct) => Done(management.OptionState(groupId,optionId,input.IsActive,null,ct));
    [HttpDelete("modifier-groups/{groupId:guid}/options/{optionId:guid}")]
    public Task<IActionResult> Retire(Guid groupId,Guid optionId,CancellationToken ct) => Done(management.OptionState(groupId,optionId,false,null,ct));
    [HttpPut("modifier-groups/{groupId:guid}/options/reorder")]
    public Task<IActionResult> ReorderOptions(Guid groupId,ReorderRequest input,CancellationToken ct) => Done(management.Sort(groupId,null,input,ct));

    [HttpGet("products/{productId:guid}/modifier-groups")]
    public Task<LinkDto[]> Links(Guid productId,CancellationToken ct) => management.Links(productId,null,ct);
    [HttpGet("products/{productId:guid}/modifier-groups/{assignmentId:guid}")]
    public async Task<LinkDto> Link(Guid productId,Guid assignmentId,CancellationToken ct) => (await management.Links(productId,null,ct)).SingleOrDefault(a => a.Id == assignmentId) ?? throw new NotFoundException("Modifier assignment",assignmentId);
    [HttpPost("products/{productId:guid}/modifier-groups")]
    public async Task<IActionResult> Assign(Guid productId,LinkInput input,CancellationToken ct) => Added(await management.SaveLink(productId,null,input,ct));
    [HttpPut("products/{productId:guid}/modifier-groups/{assignmentId:guid}")]
    public Task<IActionResult> UpdateLink(Guid productId,Guid assignmentId,LinkInput input,CancellationToken ct) => Done(management.SaveLink(productId,assignmentId,input,ct));
    [HttpDelete("products/{productId:guid}/modifier-groups/{assignmentId:guid}")]
    public Task<IActionResult> RemoveLink(Guid productId,Guid assignmentId,CancellationToken ct) => Done(management.SaveLink(productId,assignmentId,null,ct));
    [HttpPut("products/{productId:guid}/modifier-groups/reorder")]
    public Task<IActionResult> ReorderLinks(Guid productId,ReorderRequest input,CancellationToken ct) => Done(management.Sort(null,productId,input,ct));
    [HttpGet("modifier-options/{optionId:guid}/allergens")]
    public Task<WarningDto[]> Warnings(Guid optionId,CancellationToken ct) => management.OptionWarnings(optionId,ct);
    [HttpPut("modifier-options/{optionId:guid}/allergens")]
    public Task<IActionResult> ReplaceWarnings(Guid optionId,[FromBody,MaxLength(500)] Assignment[] items,CancellationToken ct) => Done(management.ReplaceWarnings(optionId,items,ct));
}

[ApiController, ApiVersion("1.0"), Authorize(Policy = Permissions.ManageProductAvailability), Route("api/v{version:apiVersion}/admin/modifier-groups/{groupId:guid}/options/{optionId:guid}/availability")]
public sealed class ModifierOptionAvailabilityController(IModifierManagement management) : ControllerBase
{
    [HttpPatch]
    public async Task<IActionResult> Availability(Guid groupId, Guid optionId, AvailabilityRequest input,CancellationToken ct)
    {
        await management.OptionState(groupId,optionId,null,input.IsAvailable,ct);
        return NoContent();
    }
}
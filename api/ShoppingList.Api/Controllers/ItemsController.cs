using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShoppingList.Api.Data;
using ShoppingList.Api.Models;

namespace ShoppingList.Api.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class ItemsController(IItemRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Item>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await repository.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Item>> Get(Guid id, CancellationToken cancellationToken)
    {
        var item = await repository.GetAsync(id, cancellationToken);
        return item is null ? NotFound() : item;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Item>> Create(ItemRequest request, CancellationToken cancellationToken)
    {
        var item = await repository.AddAsync(request.Name.Trim(), request.Quantity, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Item>> Update(Guid id, ItemRequest request, CancellationToken cancellationToken)
    {
        var item = await repository.UpdateAsync(id, request.Name.Trim(), request.Quantity, cancellationToken);
        return item is null ? NotFound() : item;
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await repository.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}

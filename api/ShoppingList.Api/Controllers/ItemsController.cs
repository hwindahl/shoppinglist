using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShoppingList.Api.Models;
using ShoppingList.Application;
using ShoppingList.Domain;

namespace ShoppingList.Api.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class ItemsController(AddItemUseCase addItemUseCase, IItemRepository itemRepository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Item>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await itemRepository.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Item>> Get(Guid id, CancellationToken cancellationToken)
    {
        var item = await itemRepository.GetAsync(id, cancellationToken);
        return item is null ? NotFound() : item;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Item>> Create(ItemRequest request, CancellationToken cancellationToken)
    {
        var item = await addItemUseCase.HandleAsync(request.Name, request.Quantity, cancellationToken);        
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ItemResponse>> Update(Guid id, ItemRequest request, CancellationToken cancellationToken)
    {
        var item = await itemRepository.GetAsync(id, cancellationToken);
        if (item is null)
            return NotFound();

        item.Rename(request.Name);
        item.ChangeQuantity(request.Quantity);
        await itemRepository.UpdateAsync(item, cancellationToken);
        return ItemResponse.FromDomain(item);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await itemRepository.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}

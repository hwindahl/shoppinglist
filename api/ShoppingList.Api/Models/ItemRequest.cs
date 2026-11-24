using System.ComponentModel.DataAnnotations;

namespace ShoppingList.Api.Models;

/// <summary>Body for creating or updating an item.</summary>
public record ItemRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Name,
    [Range(1, int.MaxValue)] int Quantity);

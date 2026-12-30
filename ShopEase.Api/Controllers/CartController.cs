using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Api.Mapping;
using ShopEase.Core.Models;
using ShopEase.Core.Services;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cart")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        string? userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        return Ok(await BuildCartDto(userId, cancellationToken));
    }

    [HttpGet("total")]
    public async Task<ActionResult<CartTotalDto>> GetTotal(CancellationToken cancellationToken)
    {
        string? userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        decimal total = await _cartService.CalculateTotalAsync(userId, cancellationToken);
        return Ok(new CartTotalDto { Total = total });
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem([FromBody] AddCartItemRequest request, CancellationToken cancellationToken)
    {
        string? userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        CartOperationResult result = await _cartService.AddProductAsync(
            userId,
            request.ProductID,
            request.Quantity,
            cancellationToken);
        if (!result.Succeeded)
        {
            return result.Message.Contains("was not found", StringComparison.Ordinal)
                ? NotFound(new ApiErrorDto { Message = result.Message })
                : BadRequest(new ApiErrorDto { Message = result.Message });
        }

        return Created("/api/cart", await BuildCartDto(userId, cancellationToken));
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<ActionResult<CartDto>> RemoveItem(int productId, CancellationToken cancellationToken)
    {
        string? userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        if (productId <= 0)
        {
            return BadRequest(new ApiErrorDto { Message = "Product ID must be a positive integer." });
        }

        CartOperationResult result = await _cartService.RemoveProductAsync(userId, productId, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(new ApiErrorDto { Message = result.Message });
        }

        return Ok(await BuildCartDto(userId, cancellationToken));
    }

    private string? GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<CartDto> BuildCartDto(string userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<CartLine> items = await _cartService.GetCartItemsAsync(userId, cancellationToken);
        decimal total = await _cartService.CalculateTotalAsync(userId, cancellationToken);
        return new CartDto
        {
            Items = items.Select(ContractMapper.ToDto).ToList(),
            Total = total
        };
    }
}

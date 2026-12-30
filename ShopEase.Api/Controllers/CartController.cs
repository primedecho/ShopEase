using Microsoft.AspNetCore.Mvc;
using ShopEase.Api.Cart;
using ShopEase.Api.Mapping;
using ShopEase.Core.Models;
using ShopEase.Core.Services;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Controllers;

[ApiController]
[Route("api/cart")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;
    private readonly IHostEnvironment _environment;

    public CartController(ICartService cartService, IHostEnvironment environment)
    {
        _cartService = cartService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        if (!IsDevelopmentCartAvailable())
        {
            return NotFound();
        }

        string cartKey = DevelopmentCartKey.Resolve(HttpContext);
        IReadOnlyList<CartLine> items = await _cartService.GetCartItemsAsync(cartKey, cancellationToken);
        decimal total = await _cartService.CalculateTotalAsync(cartKey, cancellationToken);

        return Ok(new CartDto
        {
            Items = items.Select(ContractMapper.ToDto).ToList(),
            Total = total
        });
    }

    [HttpGet("total")]
    public async Task<ActionResult<CartTotalDto>> GetTotal(CancellationToken cancellationToken)
    {
        if (!IsDevelopmentCartAvailable())
        {
            return NotFound();
        }

        string cartKey = DevelopmentCartKey.Resolve(HttpContext);
        decimal total = await _cartService.CalculateTotalAsync(cartKey, cancellationToken);
        return Ok(new CartTotalDto { Total = total });
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem([FromBody] AddCartItemRequest request, CancellationToken cancellationToken)
    {
        if (!IsDevelopmentCartAvailable())
        {
            return NotFound();
        }

        if (request.ProductID <= 0)
        {
            return BadRequest(new ApiErrorDto { Message = "Product ID must be a positive integer." });
        }

        string cartKey = DevelopmentCartKey.Resolve(HttpContext);
        CartOperationResult result = await _cartService.AddProductAsync(cartKey, request.ProductID, cancellationToken);
        if (!result.Succeeded)
        {
            return result.Message.Contains("was not found", StringComparison.Ordinal)
                ? NotFound(new ApiErrorDto { Message = result.Message })
                : BadRequest(new ApiErrorDto { Message = result.Message });
        }

        return Created("/api/cart", await BuildCartDto(cartKey, cancellationToken));
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<ActionResult<CartDto>> RemoveItem(int productId, CancellationToken cancellationToken)
    {
        if (!IsDevelopmentCartAvailable())
        {
            return NotFound();
        }

        if (productId <= 0)
        {
            return BadRequest(new ApiErrorDto { Message = "Product ID must be a positive integer." });
        }

        string cartKey = DevelopmentCartKey.Resolve(HttpContext);
        CartOperationResult result = await _cartService.RemoveProductAsync(cartKey, productId, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(new ApiErrorDto { Message = result.Message });
        }

        return Ok(await BuildCartDto(cartKey, cancellationToken));
    }

    private bool IsDevelopmentCartAvailable()
    {
        return _environment.IsDevelopment();
    }

    private async Task<CartDto> BuildCartDto(string cartKey, CancellationToken cancellationToken)
    {
        IReadOnlyList<CartLine> items = await _cartService.GetCartItemsAsync(cartKey, cancellationToken);
        decimal total = await _cartService.CalculateTotalAsync(cartKey, cancellationToken);
        return new CartDto
        {
            Items = items.Select(ContractMapper.ToDto).ToList(),
            Total = total
        };
    }
}

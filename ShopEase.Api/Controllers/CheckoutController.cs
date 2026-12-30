using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Api.Services;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class CheckoutController : ControllerBase
{
    private readonly CheckoutService _checkoutService;

    public CheckoutController(CheckoutService checkoutService)
    {
        _checkoutService = checkoutService;
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDto>> Checkout(CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        (OrderDto? order, string? error) = await _checkoutService.CheckoutAsync(userId, cancellationToken);
        if (order is null)
        {
            return BadRequest(new ApiErrorDto { Message = error ?? "Checkout could not be completed." });
        }

        return Created($"/api/orders/{order.OrderId}", order);
    }

    [HttpGet("orders/{orderId:int}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int orderId, CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        if (orderId <= 0)
        {
            return BadRequest(new ApiErrorDto { Message = "Order ID must be a positive integer." });
        }

        OrderDto? order = await _checkoutService.GetOrderAsync(userId, orderId, cancellationToken);
        if (order is null)
        {
            return NotFound(new ApiErrorDto { Message = "The order was not found." });
        }

        return Ok(order);
    }
}

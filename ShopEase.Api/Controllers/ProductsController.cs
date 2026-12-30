using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Api.Mapping;
using ShopEase.Core.Models;
using ShopEase.Core.Services;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public ProductsController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetProducts(CancellationToken cancellationToken)
    {
        IReadOnlyList<Product> products = await _catalogService.GetProductsAsync(cancellationToken);
        return Ok(products.Select(ContractMapper.ToDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetProductById(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ApiErrorDto { Message = "Product ID must be a positive integer." });
        }

        Product? product = await _catalogService.GetProductByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound(new ApiErrorDto { Message = $"Product ID {id} was not found." });
        }

        return Ok(ContractMapper.ToDto(product));
    }
}

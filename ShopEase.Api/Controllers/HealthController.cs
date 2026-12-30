using Microsoft.AspNetCore.Mvc;

namespace ShopEase.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "ok",
            service = "ShopEase.Api"
        });
    }
}

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShopEase.Api.Security;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IAntiforgery _antiforgery;

    public AuthController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IAntiforgery antiforgery)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _antiforgery = antiforgery;
    }

    [HttpGet("antiforgery")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public ActionResult<AntiforgeryTokenDto> GetAntiforgeryToken()
    {
        AntiforgeryTokenSet tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiforgeryTokenDto { Token = tokens.RequestToken ?? string.Empty });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterRequest request)
    {
        string email = InputNormalizer.NormalizeEmail(request.Email);
        var user = new IdentityUser
        {
            UserName = email,
            Email = email
        };

        IdentityResult result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            string message = result.Errors.Any(error => error.Code.Contains("Duplicate", StringComparison.OrdinalIgnoreCase))
                ? "An account with that email already exists."
                : "Registration failed. Check the email and password requirements.";
            return BadRequest(new ApiErrorDto { Message = message });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return Ok(new UserDto { Email = email });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<UserDto>> Login([FromBody] LoginRequest request)
    {
        string email = InputNormalizer.NormalizeEmail(request.Email);
        IdentityUser? user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Invalid email or password." });
        }

        Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return Unauthorized(new ApiErrorDto { Message = "This account is temporarily locked. Try again later." });
        }

        if (!result.Succeeded)
        {
            return Unauthorized(new ApiErrorDto { Message = "Invalid email or password." });
        }

        return Ok(new UserDto { Email = email });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [IgnoreAntiforgeryToken]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        IdentityUser? user = await _userManager.GetUserAsync(User);
        if (user?.Email is null)
        {
            return Unauthorized(new ApiErrorDto { Message = "Authentication is required." });
        }

        return Ok(new UserDto { Email = user.Email });
    }
}

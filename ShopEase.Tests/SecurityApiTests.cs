using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

public class SecurityApiTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.EnsureReadyAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", TestDatabase.GetConnectionString());
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
        });
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task Register_SucceedsWithValidCredentialsAndHashesPassword()
    {
        using HttpClient client = _factory.CreateClient();
        string email = AuthTestClient.NewEmail("register");

        UserDto user = await AuthTestClient.RegisterAsync(client, email);
        Assert.That(user.Email, Is.EqualTo(email));

        HttpResponseMessage me = await client.GetAsync("/api/auth/me");
        Assert.That(me.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        IdentityUser? stored = await context.Users.SingleOrDefaultAsync(item => item.Email == email);
        Assert.That(stored, Is.Not.Null);
        Assert.That(stored!.PasswordHash, Is.Not.Null.And.Not.EqualTo(AuthTestClient.Password));
        Assert.That(stored.PasswordHash, Does.Not.Contain(AuthTestClient.Password));
    }

    [Test]
    public async Task Register_RejectsInvalidInput()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage invalidEmail = await AuthTestClient.PostJsonAsync(client, "/api/auth/register", new RegisterRequest
        {
            Email = "not-an-email",
            Password = AuthTestClient.Password,
            ConfirmPassword = AuthTestClient.Password
        });
        HttpResponseMessage weakPassword = await AuthTestClient.PostJsonAsync(client, "/api/auth/register", new RegisterRequest
        {
            Email = AuthTestClient.NewEmail("weak"),
            Password = "password",
            ConfirmPassword = "password"
        });
        HttpResponseMessage mismatch = await AuthTestClient.PostJsonAsync(client, "/api/auth/register", new RegisterRequest
        {
            Email = AuthTestClient.NewEmail("mismatch"),
            Password = AuthTestClient.Password,
            ConfirmPassword = "Different1!"
        });

        Assert.That(invalidEmail.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(weakPassword.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(mismatch.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Login_SucceedsWithValidCredentials()
    {
        using HttpClient client = _factory.CreateClient();
        string email = AuthTestClient.NewEmail("login");
        await AuthTestClient.RegisterAsync(client, email);
        await AuthTestClient.LogoutAsync(client);

        await AuthTestClient.LoginAsync(client, email);

        HttpResponseMessage me = await client.GetAsync("/api/auth/me");
        UserDto? user = await me.Content.ReadFromJsonAsync<UserDto>();
        Assert.That(me.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Email, Is.EqualTo(email));
    }

    [Test]
    public async Task Login_RejectsInvalidCredentials()
    {
        using HttpClient client = _factory.CreateClient();
        string email = AuthTestClient.NewEmail("badlogin");
        await AuthTestClient.RegisterAsync(client, email);
        await AuthTestClient.LogoutAsync(client);

        HttpResponseMessage response = await AuthTestClient.PostJsonAsync(client, "/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = "WrongPass1!"
        });
        ApiErrorDto? error = await response.Content.ReadFromJsonAsync<ApiErrorDto>();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(error, Is.Not.Null);
        Assert.That(error!.Message, Is.EqualTo("Invalid email or password."));
    }

    [Test]
    public async Task Logout_ClearsAuthenticatedSession()
    {
        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);

        HttpResponseMessage before = await client.GetAsync("/api/auth/me");
        Assert.That(before.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        await AuthTestClient.LogoutAsync(client);

        HttpResponseMessage after = await client.GetAsync("/api/auth/me");
        HttpResponseMessage cart = await client.GetAsync("/api/cart");
        Assert.That(after.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(cart.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AnonymousAddToCart_IsRejected()
    {
        using HttpClient client = _factory.CreateClient();
        HttpResponseMessage products = await client.GetAsync("/api/products");
        HttpResponseMessage add = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 1 });
        HttpResponseMessage cart = await client.GetAsync("/api/cart");

        Assert.That(products.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(add.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(cart.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UnauthorizedCartAccess_IsRejected()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage cart = await client.GetAsync("/api/cart");
        HttpResponseMessage total = await client.GetAsync("/api/cart/total");
        HttpResponseMessage remove = await AuthTestClient.DeleteAsync(client, "/api/cart/items/1");

        Assert.That(cart.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(total.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Users_CannotAccessAnotherUsersCart()
    {
        using HttpClient first = _factory.CreateClient();
        using HttpClient second = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(first, AuthTestClient.NewEmail("owner"));
        await AuthTestClient.RegisterAsync(second, AuthTestClient.NewEmail("other"));

        HttpResponseMessage add = await AuthTestClient.PostJsonAsync(
            first,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 1 });
        Assert.That(add.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage otherCartResponse = await second.GetAsync("/api/cart");
        CartDto? otherCart = await otherCartResponse.Content.ReadFromJsonAsync<CartDto>();
        HttpResponseMessage ownerCartResponse = await first.GetAsync("/api/cart");
        CartDto? ownerCart = await ownerCartResponse.Content.ReadFromJsonAsync<CartDto>();

        Assert.That(otherCartResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(otherCart, Is.Not.Null);
        Assert.That(otherCart!.Items, Is.Empty);
        Assert.That(ownerCart, Is.Not.Null);
        Assert.That(ownerCart!.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task AddItem_RejectsInvalidProductIdsAndQuantities()
    {
        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);

        HttpResponseMessage invalidId = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = -5, Quantity = 1 });
        HttpResponseMessage unknownId = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 9999, Quantity = 1 });
        HttpResponseMessage zeroQuantity = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new { productID = 1, quantity = 0 });
        HttpResponseMessage hugeQuantity = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new { productID = 1, quantity = 100 });
        HttpResponseMessage invalidProductRoute = await client.GetAsync("/api/products/0");

        Assert.That(invalidId.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(unknownId.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(zeroQuantity.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(hugeQuantity.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(invalidProductRoute.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task SqlInjectionInputs_DoNotAuthenticateOrReturnUnexpectedData()
    {
        using HttpClient client = _factory.CreateClient();
        string[] payloads =
        [
            "' OR '1'='1",
            "admin@example.com' OR '1'='1",
            "'; DROP TABLE AspNetUsers; --",
            "1 OR 1=1"
        ];

        foreach (string payload in payloads)
        {
            HttpResponseMessage login = await AuthTestClient.PostJsonAsync(client, "/api/auth/login", new
            {
                email = payload,
                password = AuthTestClient.Password
            });
            HttpResponseMessage register = await AuthTestClient.PostJsonAsync(client, "/api/auth/register", new
            {
                email = payload,
                password = AuthTestClient.Password,
                confirmPassword = AuthTestClient.Password
            });

            Assert.That(login.StatusCode, Is.AnyOf(HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized));
            Assert.That(register.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        HttpResponseMessage products = await client.GetAsync("/api/products/" + Uri.EscapeDataString("1 OR 1=1"));
        string productBody = await products.Content.ReadAsStringAsync();
        Assert.That(products.StatusCode, Is.AnyOf(HttpStatusCode.BadRequest, HttpStatusCode.NotFound));
        Assert.That(productBody, Does.Not.Contain("\"productID\""));

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        Assert.That(await context.Users.CountAsync(), Is.GreaterThanOrEqualTo(0));
        Assert.That(await context.CatalogProducts.CountAsync(), Is.GreaterThanOrEqualTo(12));
    }

    [Test]
    public async Task XssInputs_AreRejectedOrEncodedAsJsonText()
    {
        using HttpClient client = _factory.CreateClient();
        const string payload = "<script>alert(1)</script>";

        HttpResponseMessage register = await AuthTestClient.PostJsonAsync(client, "/api/auth/register", new
        {
            email = payload,
            password = AuthTestClient.Password,
            confirmPassword = AuthTestClient.Password
        });
        Assert.That(register.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        HttpResponseMessage products = await client.GetAsync("/api/products");
        string json = await products.Content.ReadAsStringAsync();
        Assert.That(products.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/json"));
        Assert.That(json, Does.Not.Contain("<script>"));

        HttpResponseMessage searchSafe = await client.GetAsync("/api/products?search=" + Uri.EscapeDataString(payload));
        string searchBody = await searchSafe.Content.ReadAsStringAsync();
        Assert.That(searchSafe.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(searchBody, Does.Not.Contain("<script>alert(1)</script>"));
    }

    [Test]
    public async Task StateChangingRequests_RejectMissingOrInvalidAntiforgeryTokens()
    {
        using HttpClient client = _factory.CreateClient();
        string email = AuthTestClient.NewEmail("csrf");

        HttpResponseMessage registerWithoutToken = await AuthTestClient.PostJsonAsync(
            client,
            "/api/auth/register",
            new RegisterRequest
            {
                Email = email,
                Password = AuthTestClient.Password,
                ConfirmPassword = AuthTestClient.Password
            },
            includeAntiforgery: false);

        using HttpRequestMessage invalidRegister = new(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(new RegisterRequest
            {
                Email = email,
                Password = AuthTestClient.Password,
                ConfirmPassword = AuthTestClient.Password
            })
        };
        invalidRegister.Headers.Add(AuthTestClient.AntiforgeryHeaderName, "invalid-token");
        HttpResponseMessage registerWithInvalidToken = await client.SendAsync(invalidRegister);

        await AuthTestClient.RegisterAsync(client, email);

        HttpResponseMessage loginWithoutToken = await AuthTestClient.PostJsonAsync(
            client,
            "/api/auth/login",
            new LoginRequest { Email = email, Password = AuthTestClient.Password },
            includeAntiforgery: false);
        HttpResponseMessage addWithoutToken = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 1 },
            includeAntiforgery: false);
        HttpResponseMessage logoutWithoutToken = await AuthTestClient.PostJsonAsync(
            client,
            "/api/auth/logout",
            new { },
            includeAntiforgery: false);

        Assert.That(registerWithoutToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(registerWithInvalidToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(loginWithoutToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(addWithoutToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(logoutWithoutToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AddItem_IgnoresClientSuppliedPrice()
    {
        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);

        using HttpRequestMessage request = new(HttpMethod.Post, "/api/cart/items")
        {
            Content = new StringContent(
                """{"productID":1,"quantity":1,"price":0.01,"total":0.01}""",
                Encoding.UTF8,
                "application/json")
        };
        await AuthTestClient.AttachAntiforgeryAsync(client, request);
        HttpResponseMessage response = await client.SendAsync(request);
        CartDto? cart = await response.Content.ReadFromJsonAsync<CartDto>();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(cart, Is.Not.Null);
        Assert.That(cart!.Total, Is.EqualTo(999.99m));
        Assert.That(cart.Items[0].Price, Is.EqualTo(999.99m));
    }

    [Test]
    public async Task SecurityHeaders_ArePresentOnApiResponses()
    {
        using HttpClient client = _factory.CreateClient();
        HttpResponseMessage response = await client.GetAsync("/api/health");

        Assert.That(response.Headers.Contains("X-Content-Type-Options"), Is.True);
        Assert.That(response.Headers.GetValues("X-Content-Type-Options").Single(), Is.EqualTo("nosniff"));
        Assert.That(response.Headers.GetValues("X-Frame-Options").Single(), Is.EqualTo("DENY"));
        Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.True);
    }
}

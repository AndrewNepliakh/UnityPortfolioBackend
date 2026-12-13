using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace UnityPortfolio.Admin.Controllers;

[Route("auth")]
public class AuthController(
    IConfiguration configuration,
    IAntiforgery antiforgery) : Controller
{
    [HttpPost("login")]
    public async Task<IActionResult> Login()
    {
        await antiforgery.ValidateRequestAsync(HttpContext);

        var form = await Request.ReadFormAsync();
        var password = form["password"].ToString();
        var configuredPassword = configuration["Security:AdminPassword"];

        if (string.IsNullOrEmpty(configuredPassword) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(password),
                Encoding.UTF8.GetBytes(configuredPassword)))
        {
            return Redirect("/login?error=1");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "Admin")
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return Redirect("/");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await antiforgery.ValidateRequestAsync(HttpContext);

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return Redirect("/login");
    }
}
using System.Text;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using UnityPortfolio.Infrastructure.Services;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
public class GoogleDriveAuthController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public GoogleDriveAuthController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }
    
    [HttpGet("/api/google-drive/test")]
    public async Task<IActionResult> Test(GoogleDriveService googleDriveService)
    {
        var accessToken = await googleDriveService.GetAccessTokenAsync();

        return Ok(new { Success = !string.IsNullOrEmpty(accessToken) });
    }

    [HttpGet("/api/google-drive/authorize")]
    public IActionResult Authorize()
    {
        var clientId = _configuration["GoogleDrive:ClientId"];
        var redirectUri = _configuration["GoogleDrive:RedirectUri"]
                          ?? "http://localhost:8081/signin-google-drive";

        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        Response.Cookies.Append("GoogleDriveOAuthState", state, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(5),
            Path = "/signin-google-drive"
        });

        var authorizationUrl =
            "https://accounts.google.com/o/oauth2/v2/auth" +
            $"?client_id={Uri.EscapeDataString(clientId!)}" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
            "&response_type=code" +
            "&scope=https%3A%2F%2Fwww.googleapis.com%2Fauth%2Fdrive.file" +
            "&access_type=offline" +
            "&prompt=consent" +
            $"&state={state}";

        return Redirect(authorizationUrl);
    }

    [HttpGet("/signin-google-drive")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error)
    {
        var savedState = Request.Cookies["GoogleDriveOAuthState"];

        Response.Cookies.Delete("GoogleDriveOAuthState", new CookieOptions
        {
            Path = "/signin-google-drive"
        });

        if (!string.IsNullOrEmpty(error))
        {
            return BadRequest(new { error });
        }

        if (string.IsNullOrEmpty(code) ||
            string.IsNullOrEmpty(state) ||
            string.IsNullOrEmpty(savedState) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(state),
                Encoding.UTF8.GetBytes(savedState)))
        {
            return BadRequest("Invalid OAuth state or authorization code.");
        }

        var clientId = _configuration["GoogleDrive:ClientId"];
        var clientSecret = _configuration["GoogleDrive:ClientSecret"];
        var redirectUri = _configuration["GoogleDrive:RedirectUri"]
                          ?? "http://localhost:8081/signin-google-drive";

        var httpClient = _httpClientFactory.CreateClient();

        var tokenResponse = await httpClient.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId!,
                ["client_secret"] = clientSecret!,
                ["code"] = code,
                ["grant_type"] = "authorization_code",
                ["redirect_uri"] = redirectUri
            }));

        if (!tokenResponse.IsSuccessStatusCode)
        {
            var responseContent = await tokenResponse.Content.ReadAsStringAsync();
            return StatusCode((int)tokenResponse.StatusCode, responseContent);
        }

        var token = await tokenResponse.Content.ReadFromJsonAsync<GoogleTokenResponse>();

        if (string.IsNullOrEmpty(token?.RefreshToken))
        {
            return BadRequest("Google did not return a refresh token. Try authorizing again.");
        }

        return Ok(new { refreshToken = token.RefreshToken });
    }
    
    [HttpGet("/api/google-drive/test-upload")]
    public async Task<IActionResult> TestUpload(
        [FromServices] GoogleDriveService googleDriveService)
    {
        var content = new MemoryStream(
            Encoding.UTF8.GetBytes("Google Drive upload test"));

        var fileId = await googleDriveService.UploadFileAsync(
            content,
            "upload-test.txt",
            "text/plain");

        return Ok(new { FileId = fileId });
    }

    private class GoogleTokenResponse
    {
        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }
    }
}

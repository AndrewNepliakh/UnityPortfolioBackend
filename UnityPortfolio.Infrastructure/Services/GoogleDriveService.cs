using System.Text;
using System.Net.Http;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace UnityPortfolio.Infrastructure.Services;

public class GoogleDriveService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public GoogleDriveService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<string> GetAccessTokenAsync()
    {
        var httpClient = _httpClientFactory.CreateClient();

        var response = await httpClient.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _configuration["GoogleDrive:ClientId"]!,
                ["client_secret"] = _configuration["GoogleDrive:ClientSecret"]!,
                ["refresh_token"] = _configuration["GoogleDrive:RefreshToken"]!,
                ["grant_type"] = "refresh_token"
            }));

        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<GoogleTokenResponse>();

        return token!.AccessToken!;
    }
    
    public async Task<string> UploadFileAsync(
        Stream fileStream,
        string fileName,
        string contentType)
    {
        var accessToken = await GetAccessTokenAsync();
        var httpClient = _httpClientFactory.CreateClient();

        using var content = new MultipartContent("related");

        var metadata = new StringContent(
            JsonSerializer.Serialize(new { name = fileName }),
            Encoding.UTF8,
            "application/json");

        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        content.Add(metadata);
        content.Add(fileContent);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        request.Content = content;

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GoogleDriveFileResponse>();

        return result!.Id!;
    }

    private class GoogleDriveFileResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    private class GoogleTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }
    }
}
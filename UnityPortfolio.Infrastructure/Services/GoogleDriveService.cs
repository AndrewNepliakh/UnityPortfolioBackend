using System.Text;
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

        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Google OAuth error: {(int)response.StatusCode} {response.StatusCode}\n" +
                $"Response: {responseContent}");
        }

        var token = JsonSerializer.Deserialize<GoogleTokenResponse>(responseContent);

        return token!.AccessToken!;
    }

    public async Task<string> UploadFileAsync(
        Stream fileStream,
        string fileName,
        string contentType)
    {
        var accessToken = await GetAccessTokenAsync();
        var httpClient = _httpClientFactory.CreateClient();

        var folderId = await GetOrCreateAvatarsFolderAsync(
            httpClient,
            accessToken);

        using var content = new MultipartContent("related");

        var metadata = new StringContent(
            JsonSerializer.Serialize(new
            {
                name = fileName,
                parents = new[] { folderId }
            }),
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

        var fileId = result!.Id!;

        using var permissionRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://www.googleapis.com/drive/v3/files/{fileId}/permissions");

        permissionRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        permissionRequest.Content = JsonContent.Create(new
        {
            type = "anyone",
            role = "reader"
        });

        using var permissionResponse = await httpClient.SendAsync(permissionRequest);

        permissionResponse.EnsureSuccessStatusCode();

        return fileId;
    }

    private async Task<string> GetOrCreateAvatarsFolderAsync(
        HttpClient httpClient,
        string accessToken)
    {
        var query = Uri.EscapeDataString(
            "name = 'Avatars' and mimeType = 'application/vnd.google-apps.folder' and trashed = false");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://www.googleapis.com/drive/v3/files?q={query}&fields=files(id,name)&pageSize=1");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GoogleDriveFolderListResponse>();

        if (result?.Files?.Count > 0)
            return result.Files[0].Id!;

        using var createRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://www.googleapis.com/drive/v3/files?fields=id");

        createRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        createRequest.Content = JsonContent.Create(new
        {
            name = "Avatars",
            mimeType = "application/vnd.google-apps.folder"
        });

        using var createResponse = await httpClient.SendAsync(createRequest);

        createResponse.EnsureSuccessStatusCode();

        var folder = await createResponse.Content.ReadFromJsonAsync<GoogleDriveFileResponse>();

        return folder!.Id!;
    }

    private class GoogleDriveFileResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    private class GoogleDriveFolderListResponse
    {
        [JsonPropertyName("files")]
        public List<GoogleDriveFileResponse>? Files { get; set; }
    }

    private class GoogleTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }
    }
}

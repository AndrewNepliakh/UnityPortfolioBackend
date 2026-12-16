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


    public async Task DeleteOtherAvatarFilesAsync(string keepFileId)
    {
        var accessToken = await GetAccessTokenAsync();
        var httpClient = _httpClientFactory.CreateClient();

        var folderId = await GetOrCreateAvatarsFolderAsync(
            httpClient,
            accessToken);

        string? pageToken = null;

        do
        {
            var query = Uri.EscapeDataString(
                $"'{folderId}' in parents and trashed = false");

            var url =
                $"https://www.googleapis.com/drive/v3/files" +
                $"?q={query}&fields=nextPageToken,files(id)&pageSize=1000";

            if (!string.IsNullOrEmpty(pageToken))
                url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<GoogleDriveFileListResponse>();

            foreach (var file in result!.Files!)
            {
                if (file.Id == keepFileId)
                    continue;

                using var deleteRequest = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"https://www.googleapis.com/drive/v3/files/{file.Id}");

                deleteRequest.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);

                using var deleteResponse = await httpClient.SendAsync(deleteRequest);

                deleteResponse.EnsureSuccessStatusCode();
            }

            pageToken = result.NextPageToken;
        } while (!string.IsNullOrEmpty(pageToken));
    }


    public async Task<string> UploadContactIconAsync(
        Stream fileStream,
        string contactName,
        string fileName,
        string contentType)
    {
        var accessToken = await GetAccessTokenAsync();
        var httpClient = _httpClientFactory.CreateClient();

        var contactsFolderId = await GetOrCreateFolderAsync(
            httpClient,
            accessToken,
            "Contacts");

        var contactFolderId = await GetOrCreateFolderAsync(
            httpClient,
            accessToken,
            contactName,
            contactsFolderId);

        var fileId = await UploadFileToFolderAsync(
            httpClient,
            accessToken,
            fileStream,
            $"{Guid.NewGuid()}{Path.GetExtension(fileName)}",
            contentType,
            contactFolderId);

        await DeleteOtherFilesAsync(
            httpClient,
            accessToken,
            contactFolderId,
            fileId);

        return fileId;
    }


    private async Task<string> GetOrCreateFolderAsync(
        HttpClient httpClient,
        string accessToken,
        string folderName,
        string? parentFolderId = null)
    {
        var escapedName = folderName.Replace("\\", "\\\\").Replace("'", "\\'");

        var queryText =
            $"name = '{escapedName}' and mimeType = 'application/vnd.google-apps.folder' and trashed = false";

        if (!string.IsNullOrEmpty(parentFolderId))
            queryText += $" and '{parentFolderId}' in parents";

        var query = Uri.EscapeDataString(queryText);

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
            name = folderName,
            mimeType = "application/vnd.google-apps.folder",
            parents = string.IsNullOrEmpty(parentFolderId)
                ? null
                : new[] { parentFolderId }
        });

        using var createResponse = await httpClient.SendAsync(createRequest);

        createResponse.EnsureSuccessStatusCode();

        var folder = await createResponse.Content.ReadFromJsonAsync<GoogleDriveFileResponse>();

        return folder!.Id!;
    }

    private async Task<string> UploadFileToFolderAsync(
        HttpClient httpClient,
        string accessToken,
        Stream fileStream,
        string fileName,
        string contentType,
        string folderId)
    {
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

    private async Task DeleteOtherFilesAsync(
        HttpClient httpClient,
        string accessToken,
        string folderId,
        string keepFileId)
    {
        string? pageToken = null;

        do
        {
            var query = Uri.EscapeDataString(
                $"'{folderId}' in parents and trashed = false");

            var url =
                $"https://www.googleapis.com/drive/v3/files" +
                $"?q={query}&fields=nextPageToken,files(id)&pageSize=1000";

            if (!string.IsNullOrEmpty(pageToken))
                url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<GoogleDriveFileListResponse>();

            foreach (var file in result!.Files!)
            {
                if (file.Id == keepFileId)
                    continue;

                using var deleteRequest = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"https://www.googleapis.com/drive/v3/files/{file.Id}");

                deleteRequest.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);

                using var deleteResponse = await httpClient.SendAsync(deleteRequest);

                deleteResponse.EnsureSuccessStatusCode();
            }

            pageToken = result.NextPageToken;
        } while (!string.IsNullOrEmpty(pageToken));
    }
    
    public async Task<byte[]> DownloadFileAsync(string fileId)
    {
        var accessToken = await GetAccessTokenAsync();
        var httpClient = _httpClientFactory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://www.googleapis.com/drive/v3/files/{fileId}?alt=media");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }

    private class GoogleDriveFileListResponse
    {
        [JsonPropertyName("nextPageToken")] public string? NextPageToken { get; set; }

        [JsonPropertyName("files")] public List<GoogleDriveFileResponse>? Files { get; set; }
    }

    private class GoogleDriveFileResponse
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
    }

    private class GoogleDriveFolderListResponse
    {
        [JsonPropertyName("files")] public List<GoogleDriveFileResponse>? Files { get; set; }
    }

    private class GoogleTokenResponse
    {
        [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
    }
}
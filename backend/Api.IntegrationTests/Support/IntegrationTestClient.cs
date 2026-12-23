using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Api.DTOs;
using Api.DTOs.Auth;

namespace Api.IntegrationTests.Support;

public static class IntegrationTestClient
{
    public const string Password = "StrongPass1!";

    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    public static Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string path, T payload) =>
        client.PostAsync(path, JsonContent.Create(payload, options: JsonOptions));

    public static Task<HttpResponseMessage> PutJsonAsync<T>(this HttpClient client, string path, T payload) =>
        client.PutAsync(path, JsonContent.Create(payload, options: JsonOptions));

    public static async Task<ApiResponse<T>> ReadApiAsync<T>(this HttpResponseMessage response)
    {
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions);
        Assert.NotNull(result);
        return result!;
    }

    public static async Task<AuthResponseDto> RegisterAsync(
        this HttpClient client,
        string? email = null,
        string password = Password,
        string firstName = "Test",
        string lastName = "User"
    )
    {
        var response = await client.PostJsonAsync(
            "/api/auth/register",
            new AuthRegisterRequestDto
            {
                Email = email ?? $"user-{Guid.NewGuid():N}@example.test",
                Password = password,
                ConfirmPassword = password,
                FirstName = firstName,
                LastName = lastName,
            }
        );
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadApiAsync<AuthResponseDto>();
        Assert.Equal(ApiResponseCode.Ok, body.Code);
        Assert.NotNull(body.Data);
        return body.Data!;
    }

    public static async Task<HttpClient> CreateAuthorizedClientAsync(
        this PostgreSqlIntegrationTestBase test,
        string? email = null
    )
    {
        var auth = await test.Client.RegisterAsync(email);
        return test.CreateAuthorizedClient(auth.Tokens.AccessToken);
    }
}

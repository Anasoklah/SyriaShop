using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Identity;

namespace SyriaShop.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class AuthEndpointsTests(CatalogApiFactory factory) : CatalogTestBase(factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string TestPassword = "Pass#2026!Hardening";

    [Fact]
    public async Task Register_ReturnsTokenPair()
    {
        var email = $"user-{Guid.NewGuid():N}@test.local";

        var response = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            email, "Pass#2026!Strong"), JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var tokens = (await response.Content.ReadFromJsonAsync<TokenPairResponse>(JsonOptions))!;

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns400ProblemDetails()
    {
        await SeedIdentityAsync();
        var admin = await GetAdminCredentialsAsync();

        var response = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            admin.Email, "Pass#2026!Another"), JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400()
    {
        var email = $"weak-{Guid.NewGuid():N}@test.local";

        var response = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            email, "123"), JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenPair()
    {
        await SeedIdentityAsync();
        var admin = await GetAdminCredentialsAsync();

        var response = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            admin.Email, admin.Password), JsonOptions);

        response.EnsureSuccessStatusCode();

        var tokens = (await response.Content.ReadFromJsonAsync<TokenPairResponse>(JsonOptions))!;

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401ProblemDetails()
    {
        var (email, _) = await RegisterUniqueUserAsync();

        var response = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            email, "Definitely!Wrong#999"), JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task AdminEndpoints_RequireAdminRole()
    {
        await SeedIdentityAsync();
        var adminCredentials = await GetAdminCredentialsAsync();

        var customerEmail = $"plain-{Guid.NewGuid():N}@test.local";
        var registerResponse = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            customerEmail, "Pass#2026!Plain"), JsonOptions);
        var customerTokens = (await registerResponse.Content.ReadFromJsonAsync<TokenPairResponse>(JsonOptions))!;

        var adminToken = await LoginAsync(HttpClient, adminCredentials.Email, adminCredentials.Password);

        var body = new CategoryCreateRequest("Role Probe", "منتج دورات الأدوار", $"role-probe-{Guid.NewGuid():N}");

        var anonymous = await HttpClient.PostAsJsonAsync("/api/categories", body, JsonOptions);
        var customer = await SendWithTokenAsync(HttpClient, customerTokens.AccessToken, body);
        var admin = await SendWithTokenAsync(HttpClient, adminToken, body);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customer.StatusCode);
        Assert.Equal(HttpStatusCode.Created, admin.StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesAndInvalidatesOldToken()
    {
        var email = $"refresh-{Guid.NewGuid():N}@test.local";
        var registerResponse = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            email, "Pass#2026!Rotate"), JsonOptions);
        var original = (await registerResponse.Content.ReadFromJsonAsync<TokenPairResponse>(JsonOptions))!;

        var refreshedResponse = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(
            original.RefreshToken), JsonOptions);

        refreshedResponse.EnsureSuccessStatusCode();

        var reusedOld = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(
            original.RefreshToken), JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, reusedOld.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithExpiredStoredToken_Returns401()
    {
        var email = $"expired-{Guid.NewGuid():N}@test.local";

        var register = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            email, "Pass#2026!Expired"), JsonOptions);
        var tokens = (await register.Content.ReadFromJsonAsync<TokenPairResponse>(JsonOptions))!;

        try
        {
            Factory.Clock.Advance(TimeSpan.FromDays(8));

            var response = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(
                tokens.RefreshToken), JsonOptions);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        }
        finally
        {
            Factory.Clock.Reset();
        }
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_Returns401()
    {
        var response = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(
            $"unknown-{Guid.NewGuid():N}"), JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-sub")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Logout_WithoutValidSub_DoesNotFallBackToNameIdentifier(string? subject)
    {
        var (_, tokens) = await RegisterUniqueUserAsync();
        var userId = new JwtSecurityTokenHandler().ReadJwtToken(tokens.AccessToken).Subject;
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
        if (subject is not null)
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, subject));
        }
        var configuration = Factory.Services.GetRequiredService<IConfiguration>();
        var signingKey = configuration["Auth:SigningKey"]
            ?? throw new InvalidOperationException("Test signing configuration is missing.");
        var signed = new JwtSecurityToken(
            issuer: configuration["Auth:Issuer"],
            audience: configuration["Auth:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Authorization = new("Bearer", new JwtSecurityTokenHandler().WriteToken(signed));
        using var logout = await HttpClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, logout.StatusCode);
        using var refresh = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(tokens.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task IssuedRefreshToken_IsStoredOnlyAsSha256Hash(bool login)
    {
        var (email, tokens) = await RegisterUniqueUserAsync();
        if (login)
        {
            using var response = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestPassword));
            response.EnsureSuccessStatusCode();
            tokens = Assert.IsType<TokenPairResponse>(await response.Content.ReadFromJsonAsync<TokenPairResponse>());
        }

        var expectedHash = HashToken(tokens.RefreshToken);
        var stored = await InspectIdentityAsync(async (db, _) =>
            await db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Token == expectedHash));
        Assert.NotEqual(tokens.RefreshToken, stored.Token);
        Assert.Equal(expectedHash, stored.Token);
        Assert.Equal(32, Convert.FromHexString(tokens.RefreshToken).Length);
        Assert.False(await InspectIdentityAsync(async (db, _) =>
            await db.RefreshTokens.AnyAsync(t => t.Token == tokens.RefreshToken || t.ReplacedByToken == tokens.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_WithStoredHash_Returns401()
    {
        var (_, tokens) = await RegisterUniqueUserAsync();
        var storedHash = await InspectIdentityAsync(async (db, _) =>
            await db.RefreshTokens.Where(t => t.Token == HashToken(tokens.RefreshToken)).Select(t => t.Token).SingleAsync());
        using var response = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(storedHash));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        // Presenting a hash must not consume the actual raw token.
        using var rawResponse = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(tokens.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, rawResponse.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Refresh_WithEmptyToken_Returns401(string? token)
    {
        using var response = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(token));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Invalid refresh token.", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Refresh_RotationStoresReplacementHash_AndReuseRevokesReplacement()
    {
        var (_, original) = await RegisterUniqueUserAsync();
        using var refresh = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(original.RefreshToken));
        refresh.EnsureSuccessStatusCode();
        var replacement = Assert.IsType<TokenPairResponse>(await refresh.Content.ReadFromJsonAsync<TokenPairResponse>());
        var stored = await InspectIdentityAsync(async (db, _) =>
            await db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Token == HashToken(original.RefreshToken)));
        Assert.NotNull(stored.RevokedAt);
        Assert.Equal(HashToken(replacement.RefreshToken), stored.ReplacedByToken);
        Assert.NotEqual(replacement.RefreshToken, stored.ReplacedByToken);
        using var reuse = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(original.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        using var reuseReplacement = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(replacement.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuseReplacement.StatusCode);
    }

    [Fact]
    public async Task Login_FiveFailures_LocksForFifteenMinutes_WithGenericError()
    {
        var (email, _) = await RegisterUniqueUserAsync();
        var before = DateTimeOffset.UtcNow;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await AssertInvalidLoginAsync(email, "Wrong#Password2026!");
        }

        await AssertInvalidLoginAsync(email, TestPassword);
        await AssertInvalidLoginAsync($"unknown-{Guid.NewGuid():N}@test.local", TestPassword);
        var state = await InspectIdentityAsync(async (_, users) =>
        {
            var user = Assert.IsType<SyriaShop.Infrastructure.Identity.ApplicationUser>(await users.FindByEmailAsync(email));
            return (user.LockoutEnabled, user.LockoutEnd);
        });
        Assert.True(state.LockoutEnabled);
        var lockoutEnd = Assert.IsType<DateTimeOffset>(state.LockoutEnd);
        Assert.InRange(lockoutEnd, before.AddMinutes(15), DateTimeOffset.UtcNow.AddMinutes(15));
    }

    [Fact]
    public async Task Login_SuccessBeforeThreshold_ResetsFailedAttempts()
    {
        var (email, _) = await RegisterUniqueUserAsync();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await AssertInvalidLoginAsync(email, "Wrong#Password2026!");
        }
        Assert.Equal(4, await GetFailedAttemptsAsync(email));
        using var success = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestPassword));
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.Equal(0, await GetFailedAttemptsAsync(email));
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await AssertInvalidLoginAsync(email, "Wrong#Password2026!");
        }
        using var successAgain = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestPassword));
        Assert.Equal(HttpStatusCode.OK, successAgain.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesAllCallerSessions_AndPersistsWithoutAffectingOtherUser()
    {
        var (email, first) = await RegisterUniqueUserAsync();
        using var login = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestPassword));
        login.EnsureSuccessStatusCode();
        var second = Assert.IsType<TokenPairResponse>(await login.Content.ReadFromJsonAsync<TokenPairResponse>());
        var (_, other) = await RegisterUniqueUserAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Authorization = new("Bearer", first.AccessToken);
        using var logout = await HttpClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Empty(await logout.Content.ReadAsByteArrayAsync());
        var hashes = new[] { HashToken(first.RefreshToken), HashToken(second.RefreshToken) };
        var revoked = await InspectIdentityAsync(async (db, _) =>
            await db.RefreshTokens.AsNoTracking().Where(t => hashes.Contains(t.Token)).Select(t => t.RevokedAt).ToListAsync());
        Assert.Equal(2, revoked.Count);
        Assert.All(revoked, value => Assert.NotNull(value));
        foreach (var token in new[] { first.RefreshToken, second.RefreshToken })
        {
            using var refresh = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(token));
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        }
        using var otherRefresh = await HttpClient.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(other.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, otherRefresh.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutToken_Returns401()
    {
        using var response = await HttpClient.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(string Email, TokenPairResponse Tokens)> RegisterUniqueUserAsync()
    {
        var email = $"hardening-{Guid.NewGuid():N}@test.local";
        using var register = await HttpClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestPassword));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return (email, Assert.IsType<TokenPairResponse>(await register.Content.ReadFromJsonAsync<TokenPairResponse>()));
    }

    private async Task AssertInvalidLoginAsync(string email, string password)
    {
        using var response = await HttpClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Invalid credentials.", problem.RootElement.GetProperty("detail").GetString());
    }

    private Task<int> GetFailedAttemptsAsync(string email) => InspectIdentityAsync(async (_, users) =>
    {
        var user = Assert.IsType<SyriaShop.Infrastructure.Identity.ApplicationUser>(await users.FindByEmailAsync(email));
        return await users.GetAccessFailedCountAsync(user);
    });

    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static async Task<HttpResponseMessage> SendWithTokenAsync(HttpClient baseClient, string token, CategoryCreateRequest body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/categories")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new("Bearer", token);

        return await baseClient.SendAsync(request);
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Helpdesk.Tests;

public sealed class ApiIntegrationTests : IAsyncLifetime
{
    private const string Issuer = "helpdesk-test";
    private const string Audience = "helpdesk-test-client";
    private const string DevelopmentToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJoZWxwZGVzay1kZXYiLCJhdWQiOiJodHRwOi8vbG9jYWxob3N0OjUwODAiLCJzdWIiOiJkZW1vLXVzZXIiLCJlbWFpbCI6ImRlbW8tdXNlckBoZWxwZGVzay5sb2NhbCIsIm5hbWUiOiJEZW1vIFVzZXIiLCJpYXQiOjE3OTc0NjQyODksIm5iZiI6MTc5NzQ2NDI4OSwiZXhwIjoxODAwMTQyNjg5LCJqdGkiOiJoZWxwZGVzay1kZW1vLXYzIn0.Whs4f4z9y3a-iO1b3WDnPTO_KUQfwWjV4tQi_RlMKSM";
    private static readonly byte[] SigningKey = Encoding.UTF8.GetBytes("test-only-signing-key-long-enough-0123456789");
    private readonly string database = $"HelpdeskTests_{Guid.NewGuid():N}";
    private readonly string connectionString;
    private WebApplicationFactory<Program> factory = null!;
    private HttpClient client = null!;

    public ApiIntegrationTests()
    {
        connectionString = $"Server=(localdb)\\MSSQLLocalDB;Database={database};Integrated Security=True;TrustServerCertificate=True";
    }

    public async Task InitializeAsync()
    {
        factory = new HelpdeskFactory(connectionString);
        client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        Assert.Contains(database, db.Database.GetConnectionString());
        await db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        factory.Dispose();
        var options = new DbContextOptionsBuilder<HelpdeskDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new HelpdeskDbContext(options);
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Ticket_routes_require_authentication()
    {
        var response = await client.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_without_subject_is_rejected()
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(null));

        var response = await client.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Fixed_demo_token_is_accepted_only_in_development()
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", DevelopmentToken);
        var outsideDevelopment = await client.PostAsJsonAsync("/api/tickets", new { title = "", description = "", priority = "Low" });
        Assert.Equal(HttpStatusCode.Unauthorized, outsideDevelopment.StatusCode);

        using var developmentFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var developmentClient = developmentFactory.CreateClient();
        developmentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", DevelopmentToken);
        var inDevelopment = await developmentClient.PostAsJsonAsync("/api/tickets", new { title = "", description = "", priority = "Low" });
        Assert.Equal(HttpStatusCode.BadRequest, inDevelopment.StatusCode);
    }

    [Fact]
    public async Task Ticket_flow_validates_ids_errors_and_transitions()
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("operator-1"));

        var createdResponse = await client.PostAsJsonAsync("/api/tickets", new
        {
            title = "  Network outage  ",
            description = "  Office network is unavailable  ",
            priority = "High",
            createdBy = "forged-user"
        });
        Assert.True(createdResponse.StatusCode == HttpStatusCode.Created, await createdResponse.Content.ReadAsStringAsync());
        var ticket = await createdResponse.Content.ReadFromJsonAsync<TicketDto>();
        Assert.NotNull(ticket);
        Assert.Equal("Network outage", ticket.Title);
        Assert.Equal("operator-1", ticket.CreatedBy);
        Assert.Equal(TicketStatus.Open.ToString(), ticket.Status);

        Guid creatorId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
            var creator = await db.Users.SingleAsync(user => user.Subject == "operator-1");
            Assert.Equal("operator-1@example.test", creator.Email);
            Assert.Equal("operator-1", creator.DisplayName);
            creatorId = creator.Id;
            Assert.Equal(creatorId, (await db.Tickets.SingleAsync(value => value.Id == ticket.Id)).CreatedBy);
        }

        var list = await client.GetFromJsonAsync<TicketPageDto>("/api/tickets?q=network");
        Assert.NotNull(list);
        Assert.Equal(1, list.TotalCount);

        await CreateTicket("Build 100% capacity", "Routine test for literal wildcard.");
        await CreateTicket("Build 100X capacity", "Workstation has a connection issue.");
        await CreateTicket("Build 100_ capacity", "This ticket contains an underscore.");
        await CreateTicket("Build 100A capacity", "This ticket contains a letter.");
        var literalWildcard = await client.GetFromJsonAsync<TicketPageDto>($"/api/tickets?q={Uri.EscapeDataString("build 100%")}");
        Assert.Equal(1, literalWildcard!.TotalCount);
        var literalUnderscore = await client.GetFromJsonAsync<TicketPageDto>($"/api/tickets?q={Uri.EscapeDataString("build 100_")}");
        Assert.Equal(1, literalUnderscore!.TotalCount);
        var descriptionPrefix = await client.GetFromJsonAsync<TicketPageDto>("/api/tickets?q=workstation");
        Assert.Equal(1, descriptionPrefix!.TotalCount);

        var malformedId = await client.GetAsync("/api/tickets/not-a-guid");
        Assert.Equal(HttpStatusCode.BadRequest, malformedId.StatusCode);
        using (var body = JsonDocument.Parse(await malformedId.Content.ReadAsStringAsync()))
            Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("id", out _));

        var missing = await client.GetAsync($"/api/tickets/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var invalidTitle = await client.PostAsJsonAsync("/api/tickets", new
        {
            title = "x",
            description = "A detailed report",
            priority = "Low"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidTitle.StatusCode);
        using (var body = JsonDocument.Parse(await invalidTitle.Content.ReadAsStringAsync()))
            Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("title", out _));

        var comment = await client.PostAsJsonAsync($"/api/tickets/{ticket.Id}/comments", new { text = "Investigating now" });
        Assert.Equal(HttpStatusCode.Created, comment.StatusCode);
        var comments = await client.GetFromJsonAsync<CommentDto[]>($"/api/tickets/{ticket.Id}/comments");
        var createdComment = Assert.Single(comments!);
        Assert.Equal("operator-1", createdComment.CreatedBy);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
            Assert.Equal(creatorId, (await db.Comments.SingleAsync()).CreatedBy);
        }

        var transition = await client.PatchAsJsonAsync($"/api/tickets/{ticket.Id}/status", new { status = "InProgress" });
        Assert.Equal(HttpStatusCode.OK, transition.StatusCode);
        var invalidTransition = await client.PatchAsJsonAsync($"/api/tickets/{ticket.Id}/status", new { status = "Closed" });
        Assert.Equal(HttpStatusCode.Conflict, invalidTransition.StatusCode);

        var update = await client.PutAsJsonAsync($"/api/tickets/{ticket.Id}", new
        {
            title = "Network outage updated",
            description = "  Office network remains unavailable  ",
            priority = "Medium"
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedTicket = await update.Content.ReadFromJsonAsync<TicketDto>();
        Assert.Equal(TicketStatus.InProgress.ToString(), updatedTicket!.Status);
        Assert.Equal("operator-1", updatedTicket.CreatedBy);

        var concurrentTicketResponse = await client.PostAsJsonAsync("/api/tickets", new
        {
            title = "Concurrent update",
            description = "Checking simultaneous transitions",
            priority = "Low"
        });
        Assert.Equal(HttpStatusCode.Created, concurrentTicketResponse.StatusCode);
        var concurrentTicket = await concurrentTicketResponse.Content.ReadFromJsonAsync<TicketDto>();
        var firstChange = client.PatchAsJsonAsync($"/api/tickets/{concurrentTicket!.Id}/status", new { status = "InProgress" });
        var secondChange = client.PatchAsJsonAsync($"/api/tickets/{concurrentTicket.Id}/status", new { status = "InProgress" });
        var concurrentResponses = await Task.WhenAll(firstChange, secondChange);
        Assert.Single(concurrentResponses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(concurrentResponses, response => response.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Concurrent_first_writes_for_same_subject_create_one_user()
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("first-write-user"));

        var responses = await Task.WhenAll(
            CreateTicketResponse("First ticket", "Created during concurrent user provisioning."),
            CreateTicketResponse("Second ticket", "Also created during concurrent user provisioning."));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        Assert.Equal(1, await db.Users.CountAsync(user => user.Subject == "first-write-user"));
    }

    private static string CreateToken(string? subject)
    {
        IEnumerable<Claim> claims = subject is null
            ? Array.Empty<Claim>()
            : [new Claim("sub", subject), new Claim("email", $"{subject}@example.test"), new Claim("name", subject)];
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(SigningKey), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task CreateTicket(string title, string description)
    {
        var response = await client.PostAsJsonAsync("/api/tickets", new { title, description, priority = "Low" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<HttpResponseMessage> CreateTicketResponse(string title, string description) =>
        client.PostAsJsonAsync("/api/tickets", new { title, description, priority = "Low" });

    private sealed class HelpdeskFactory(string connection) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Helpdesk"] = connection
                }));
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped(_ => new HelpdeskDbContext(
                    new DbContextOptionsBuilder<HelpdeskDbContext>().UseSqlServer(connection).Options));
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = Issuer,
                        ValidateAudience = true,
                        ValidAudience = Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(SigningKey),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };
                });
            });
        }
    }

    private sealed record TicketDto(Guid Id, string Title, string CreatedBy, string Status);
    private sealed record TicketPageDto(IReadOnlyList<TicketDto> Items, int Page, int PageSize, int TotalCount);
    private sealed record CommentDto(Guid Id, Guid TicketId, string Text, string CreatedBy);
}

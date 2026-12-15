using System.Text;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Infrastructure.Data;
using UnityPortfolio.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    $"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8081"}");

builder.Services.AddDbContext<PortfolioDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("PortfolioDatabase"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PortfolioFrontend", policy =>
    {
        policy
            .WithOrigins(
                "https://andrewnepliakh.github.io",
                "http://localhost:63343"
            )
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddScoped<GoogleDriveService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PortfolioFrontend");

app.Use(async (HttpContext context, RequestDelegate next) =>
{
    var method = context.Request.Method;

    if (method is "POST" or "PUT" or "PATCH" or "DELETE")
    {
        var configuredKey = builder.Configuration["Security:AdminApiKey"];
        var requestKey = context.Request.Headers["X-Admin-Key"].ToString();

        var isAuthorized = !string.IsNullOrEmpty(configuredKey) &&
                           CryptographicOperations.FixedTimeEquals(
                               Encoding.UTF8.GetBytes(configuredKey),
                               Encoding.UTF8.GetBytes(requestKey));

        if (!isAuthorized)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
    }

    await next(context);
});

app.UseAuthorization();
app.MapControllers();

app.Run();
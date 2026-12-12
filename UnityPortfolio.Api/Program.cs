using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    $"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

builder.Services.AddDbContext<PortfolioDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("PortfolioDatabase"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PortfolioFrontend", policy =>
    {
        policy
            .WithOrigins("https://andrewnepliakh.github.io")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PortfolioFrontend");
app.UseAuthorization();
app.MapControllers();

app.Run();
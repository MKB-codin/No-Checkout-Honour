using HonourSelfCheckoutServer.Configuration;
using HonourSelfCheckoutServer.Data;
using HonourSelfCheckoutServer.Helpers;
using HonourSelfCheckoutServer.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// Secrets come from configuration only: user-secrets locally, environment
// variables in CI/production. appsettings.json holds empty placeholders.
builder.Services.AddAppSecrets(builder.Configuration);
builder.Services.AddSingleton<IEncryptionService, AesEncryptionService>();
// Real Google geocoding at runtime; tests replace IGeocodingService with a fake.
builder.Services.AddHttpClient<IGeocodingService, GoogleGeocodingService>(client =>
    client.Timeout = TimeSpan.FromSeconds(10));

// Conditionally register the database context based on the environment
if (builder.Environment.IsEnvironment("Testing"))
{
    // For integration tests, use an in-memory database
    builder.Services.AddDbContext<DatabaseContext>(options =>
        options.UseInMemoryDatabase("TestDatabase"));
}
else
{
    // For development/production, use SQL Server
    builder.Services.AddDbContext<DatabaseContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString(SecretsConfiguration.ConnectionStringName)));
}

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Fail fast, with one message listing everything that is missing.
app.Services.EnsureRequiredSecrets(app.Environment);
StripeConfiguration.ApiKey = app.Services.GetRequiredService<IOptions<StripeOptions>>().Value.SecretKey;

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API V1");
        options.RoutePrefix = string.Empty;
        options.DocumentTitle = "SelfCheckout";
        options.EnableDeepLinking();
        options.DisplayOperationId();
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/api/health", () => Results.Ok(new { status = "Server is running" }));

app.Run();

public partial class Program { }

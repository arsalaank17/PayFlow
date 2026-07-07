using Amazon.DynamoDBv2;
using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core + MySQL (via Pomelo). We pin an explicit server version so app
// startup does not need to reach the database just to detect its version.
var connectionString = builder.Configuration.GetConnectionString("MySql");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

// DynamoDB client, pointed at DynamoDB Local. Credentials are dummy values —
// DynamoDB Local ignores them. Registered as a singleton (thread-safe, reusable).
builder.Services.AddSingleton<IAmazonDynamoDB>(_ =>
    new AmazonDynamoDBClient("local", "local",
        new AmazonDynamoDBConfig { ServiceURL = builder.Configuration["Dynamo:ServiceUrl"] }));

// Application services (business logic). Scoped = one instance per request.
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IIdempotencyStore, DynamoIdempotencyStore>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

var app = builder.Build();

// Apply pending EF Core migrations on startup so the schema exists. Retry a few
// times because in Docker the database container may still be starting up.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            db.Database.Migrate();
            break;
        }
        catch (Exception ex) when (attempt < 10)
        {
            app.Logger.LogWarning(ex,
                "Database not ready (attempt {Attempt}/10); retrying in 3s...", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

// Ensure the DynamoDB idempotency table exists. Best-effort: if DynamoDB is not
// reachable (e.g. in a test that doesn't use it), log and carry on.
try
{
    var dynamo = app.Services.GetRequiredService<IAmazonDynamoDB>();
    await DynamoIdempotencyStore.EnsureTableAsync(dynamo);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Could not ensure DynamoDB idempotency table at startup.");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposed so integration tests can bootstrap the app via
// WebApplicationFactory<Program>. (Top-level statements otherwise make Program
// internal.)
public partial class Program { }

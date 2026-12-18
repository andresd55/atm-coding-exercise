using System.Text.Json.Serialization;
using ATM.Api.ExceptionHandling;
using ATM.Application;
using ATM.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("ATM")
    ?? throw new InvalidOperationException(
        "Connection string 'ATM' was not found.");

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();

// Exposes the entry point to the integration tests.
public partial class Program;

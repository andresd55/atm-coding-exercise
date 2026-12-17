using ATM.Api.ExceptionHandling;
using ATM.Application;
using ATM.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Register application services.
builder.Services.AddApplication();

// Register API services.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Register infrastructure services.
var connectionString = builder.Configuration.GetConnectionString("ATM")
    ?? throw new InvalidOperationException(
        "Connection string 'ATM' was not found.");

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
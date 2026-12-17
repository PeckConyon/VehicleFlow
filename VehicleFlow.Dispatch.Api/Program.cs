using Microsoft.EntityFrameworkCore;
using VehicleFlow.Dispatch.Api.Data;
using VehicleFlow.Dispatch.Api.Services;
using VehicleFlow.Dispatch.Api.Options;
using VehicleFlow.Dispatch.Api.Workers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Bind Dispatch settings for consumers that request IOptions<KafkaOptions>.
builder.Services.AddOptions<KafkaOptions>()
    .BindConfiguration(KafkaOptions.SectionName)
    .Validate(o => !string.IsNullOrWhiteSpace(o.BootstrapServers), "Kafka:BootstrapServers is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId), "Kafka:ClientId is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.GroupId), "Kafka:GroupId is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Topic), "Kafka:Topic is required.")
    .Validate(o => !o.EnableAutoCommit && !o.EnableAutoOffsetStore,
        "Dispatch requires manual offset management.")
    .ValidateOnStart();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure the Dispatch DefaultConnection.");

builder.Services.AddDbContext<DispatchDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<BookingEventHandler>();
builder.Services.AddHostedService<BookingEventsConsumerWorker>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

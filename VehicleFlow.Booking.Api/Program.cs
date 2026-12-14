using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Messaging;
using VehicleFlow.Booking.Api.Options;
using VehicleFlow.Booking.Api.Services;
using VehicleFlow.Booking.Api.Workers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

builder.Services.AddOptions<KafkaOptions>()
    .BindConfiguration(KafkaOptions.SectionName)
    .Validate(o => !string.IsNullOrWhiteSpace(o.BootstrapServers),
        "Kafka:BootstrapServers is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId),
        "Kafka:ClientId is required.")
    .Validate(o => !o.EnableIdempotence || o.Acks == Confluent.Kafka.Acks.All,
        "Kafka idempotence requires Acks=All.");

builder.Services.AddSingleton<IKafkaProducer, KafkaProducer>();

builder.Services.AddOptions<OutboxOptions>()
    .BindConfiguration("Outbox")
    .Validate(o => o.PollInterval > TimeSpan.Zero && o.PollInterval <= TimeSpan.FromDays(1),
        "Outbox polling interval must be positive and at most one day.")
    .Validate(o => o.ShutdownGracePeriod > TimeSpan.Zero && o.ShutdownGracePeriod <= TimeSpan.FromSeconds(25),
        "Outbox shutdown grace period must be positive and at most 25 seconds.");

builder.Services.AddScoped<OutboxPublisher>();
if (builder.Configuration.GetValue<bool>("Outbox:Enabled"))
    builder.Services.AddHostedService<OutboxPublisherWorker>();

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

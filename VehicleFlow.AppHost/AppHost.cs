var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject(
    "booking-api",
    "../VehicleFlow.Booking.Api/VehicleFlow.Booking.Api.csproj");

builder.AddDotnetProject(
    "dispatch-api",
    "../VehicleFlow.Dispatch.Api/VehicleFlow.Dispatch.Api.csproj")
    .WithReplicas(3);

builder.Build().Run();

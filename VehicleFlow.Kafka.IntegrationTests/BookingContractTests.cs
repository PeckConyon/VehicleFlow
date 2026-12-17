using System.Text.Json;
using VehicleFlow.Contracts.Events.Bookings;
using Xunit;

namespace VehicleFlow.Kafka.IntegrationTests;

public class BookingContractTests
{
    [Fact]
    public void BookingCreatedV1_PreservesExistingKafkaJson()
    {
        // Keep this fixture independent of the C# records so a rename breaks the test.
        const string json = """
            {
              "eventId": "66d995eb-354d-4fbb-bb60-036ad856c1f9",
              "eventType": "BookingCreated",
              "schemaVersion": 1,
              "occurredAtUtc": "2026-01-01T08:00:00Z",
              "tenantId": "11111111-1111-1111-1111-111111111111",
              "bookingId": "22222222-2222-2222-2222-222222222222",
              "aggregateVersion": 1,
              "correlationId": "request-1",
              "causationId": "request-1",
              "data": {
                "customerId": "33333333-3333-3333-3333-333333333333",
                "pickupDescription": "Airport",
                "dropOffDescription": "City",
                "plannedStartUtc": "2026-01-02T08:00:00Z",
                "plannedEndUtc": "2026-01-02T09:00:00Z",
                "agreedFare": 50,
                "currency": "NZD",
                "notificationRecipientUserIds": []
              }
            }
            """;

        var envelope = JsonSerializer.Deserialize<BookingEventEnvelope<BookingCreatedData>>(
            json, JsonSerializerOptions.Web);

        Assert.NotNull(envelope);
        Assert.Equal(BookingEventTypes.BookingCreated, envelope.EventType);
        using var expected = JsonDocument.Parse(json);
        var actual = JsonSerializer.SerializeToElement(envelope, JsonSerializerOptions.Web);
        Assert.True(JsonElement.DeepEquals(expected.RootElement, actual));
    }
}

using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SagaFlow.ShippingService.API.Swagger;

internal sealed class RequestExampleOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        switch (operation.OperationId)
        {
            case "GetShipmentByOrderId":
                SetJsonResponse(operation, "200", "Shipment record found for the requested order.", ShipmentExample());
                SetJsonResponse(operation, "404", "No shipment exists for the supplied order ID.", ShipmentNotFoundExample());
                break;

            case "SimulateShipmentFailure":
                SetJsonRequestExample(operation, SimulateFailureRequestExample());
                SetJsonResponse(operation, "200", "Failure simulation flag updated successfully.", SimulateFailureEnabledResponseExample());
                SetJsonResponse(operation, "400", "Validation failed for the request body.", ValidationProblemExample());
                break;
        }
    }

    private static void SetJsonRequestExample(OpenApiOperation operation, JsonNode example)
    {
        if (operation.RequestBody?.Content is null)
        {
            return;
        }

        if (operation.RequestBody.Content.TryGetValue("application/json", out var mediaType) && mediaType is not null)
        {
            mediaType.Example = example;
        }
    }

    private static void SetJsonResponse(OpenApiOperation operation, string statusCode, string description, JsonNode example)
    {
        var responses = operation.Responses;
        if (responses is null || !responses.TryGetValue(statusCode, out var response) || response is null)
        {
            return;
        }

        response.Description = description;

        if (response.Content is not null
            && response.Content.TryGetValue("application/json", out var mediaType)
            && mediaType is not null)
        {
            mediaType.Example = example;
        }
    }

    private static JsonObject ShipmentExample()
    {
        return new JsonObject
        {
            ["id"] = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
            ["orderId"] = "b3fc2c96-3f66-afa6-5717-4562b3fc2c96",
            ["customerId"] = "customer-42",
            ["address"] = "123 Main Street, New York, NY 10001",
            ["status"] = "Created",
            ["trackingNumber"] = "SFW-20260406-A1B2C3D4",
            ["createdAt"] = "2026-04-06T10:30:00Z",
            ["updatedAt"] = "2026-04-06T10:30:02Z"
        };
    }

    private static JsonObject SimulateFailureRequestExample()
    {
        return new JsonObject
        {
            ["shouldFail"] = true
        };
    }

    private static JsonObject SimulateFailureEnabledResponseExample()
    {
        return new JsonObject
        {
            ["shouldFail"] = true,
            ["message"] = "Shipment failure simulation ENABLED. Next CreateShipment will publish ShipmentFailedEvent."
        };
    }

    private static JsonObject ValidationProblemExample()
    {
        return new JsonObject
        {
            ["type"] = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            ["title"] = "One or more validation errors occurred.",
            ["status"] = 400,
            ["errors"] = new JsonObject
            {
                ["shouldFail"] = new JsonArray
                {
                    "The ShouldFail field is required."
                }
            }
        };
    }

    private static JsonObject ShipmentNotFoundExample()
    {
        return new JsonObject
        {
            ["type"] = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            ["title"] = "Shipment not found",
            ["status"] = 404,
            ["detail"] = "No shipment found for order '11111111-1111-1111-1111-111111111111'."
        };
    }
}

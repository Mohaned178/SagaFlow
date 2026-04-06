using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SagaFlow.OrderService.API.Swagger;

internal sealed class RequestExampleOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        switch (operation.OperationId)
        {
            case "PlaceOrder":
                SetJsonRequestExample(operation, PlaceOrderRequestExample());
                SetJsonResponse(operation, "201", "Order accepted and saga started.", PlaceOrderResponseExample());
                SetJsonResponse(operation, "400", "Validation failed for the request body.", ValidationProblemExample());
                break;

            case "GetAllOrders":
                SetJsonResponse(operation, "200", "Paginated order list filtered by the optional state query parameter.", PagedOrdersExample());
                SetJsonResponse(operation, "400", "Validation failed for the query string parameters.", ValidationProblemExample());
                break;

            case "GetOrderById":
                SetJsonResponse(operation, "200", "Order found with its current state and transition timeline.", OrderDetailsExample());
                SetJsonResponse(operation, "404", "No order exists for the supplied ID.", OrderNotFoundExample());
                break;

            case "CancelOrder":
                SetJsonResponse(operation, "202", "Cancellation request accepted for saga processing.", CancelOrderResponseExample());
                SetJsonResponse(operation, "400", "The order cannot be cancelled in its current state.", ValidationProblemExample());
                SetJsonResponse(operation, "404", "No order exists for the supplied ID.", OrderNotFoundExample());
                break;

            case "GetOrderHistory":
                SetJsonResponse(operation, "200", "Ordered saga history for the requested order.", OrderHistoryExample());
                SetJsonResponse(operation, "404", "No order exists for the supplied ID.", OrderNotFoundExample());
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

    private static JsonObject PlaceOrderRequestExample()
    {
        return new JsonObject
        {
            ["customerId"] = "customer-42",
            ["productId"] = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
            ["quantity"] = 2,
            ["amount"] = 199.99,
            ["shippingAddress"] = "123 Main Street, New York, NY 10001"
        };
    }

    private static JsonObject PlaceOrderResponseExample()
    {
        return new JsonObject
        {
            ["orderId"] = "11111111-1111-1111-1111-111111111111",
            ["state"] = "Pending",
            ["currentSagaState"] = "Pending"
        };
    }

    private static JsonObject PagedOrdersExample()
    {
        return new JsonObject
        {
            ["items"] = new JsonArray
            {
                OrderSummaryExample()
            },
            ["pageNumber"] = 1,
            ["pageSize"] = 20,
            ["totalCount"] = 1,
            ["totalPages"] = 1
        };
    }

    private static JsonObject OrderDetailsExample()
    {
        var order = OrderSummaryExample();
        order["timeline"] = OrderHistoryItemsExample();
        return order;
    }

    private static JsonObject OrderSummaryExample()
    {
        return new JsonObject
        {
            ["id"] = "11111111-1111-1111-1111-111111111111",
            ["customerId"] = "customer-42",
            ["productId"] = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
            ["quantity"] = 2,
            ["amount"] = 199.99,
            ["shippingAddress"] = "123 Main Street, New York, NY 10001",
            ["state"] = "Completed",
            ["currentSagaState"] = "Completed",
            ["failureReason"] = null,
            ["createdAt"] = "2026-04-06T10:30:00Z",
            ["updatedAt"] = "2026-04-06T10:30:05Z"
        };
    }

    private static JsonArray OrderHistoryExample()
    {
        return OrderHistoryItemsExample();
    }

    private static JsonArray OrderHistoryItemsExample()
    {
        return new JsonArray
        {
            new JsonObject
            {
                ["event"] = "OrderPlacedEvent",
                ["fromState"] = "Initial",
                ["toState"] = "Pending",
                ["isSuccess"] = true,
                ["details"] = "Order placed successfully; dispatching ReserveInventoryCommand.",
                ["timestamp"] = "2026-04-06T10:30:00Z"
            },
            new JsonObject
            {
                ["event"] = "InventoryReservedEvent",
                ["fromState"] = "Pending",
                ["toState"] = "ProcessingPayment",
                ["isSuccess"] = true,
                ["details"] = "Inventory reserved successfully; dispatching ProcessPaymentCommand.",
                ["timestamp"] = "2026-04-06T10:30:01Z"
            },
            new JsonObject
            {
                ["event"] = "PaymentProcessedEvent",
                ["fromState"] = "ProcessingPayment",
                ["toState"] = "CreatingShipment",
                ["isSuccess"] = true,
                ["details"] = "Payment processed successfully; dispatching CreateShipmentCommand.",
                ["timestamp"] = "2026-04-06T10:30:03Z"
            },
            new JsonObject
            {
                ["event"] = "ShipmentCreatedEvent",
                ["fromState"] = "CreatingShipment",
                ["toState"] = "Completed",
                ["isSuccess"] = true,
                ["details"] = "Shipment created successfully with tracking number 'TRK-20260406-0001'.",
                ["timestamp"] = "2026-04-06T10:30:05Z"
            }
        };
    }

    private static JsonObject CancelOrderResponseExample()
    {
        return new JsonObject
        {
            ["orderId"] = "11111111-1111-1111-1111-111111111111",
            ["message"] = "Cancellation request accepted."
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
                ["pageSize"] = new JsonArray
                {
                    "Page size must be between 1 and 100."
                }
            }
        };
    }

    private static JsonObject OrderNotFoundExample()
    {
        return new JsonObject
        {
            ["type"] = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            ["title"] = "Order not found",
            ["status"] = 404,
            ["detail"] = "Order '11111111-1111-1111-1111-111111111111' not found."
        };
    }
}

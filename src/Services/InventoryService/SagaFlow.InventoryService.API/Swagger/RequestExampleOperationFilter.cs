using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SagaFlow.InventoryService.API.Swagger;

internal sealed class RequestExampleOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        switch (operation.OperationId)
        {
            case "CreateProduct":
                SetJsonRequestExample(operation, CreateProductRequestExample());
                SetJsonResponse(operation, "201", "Product created successfully.", ProductExample());
                SetJsonResponse(operation, "400", "Validation failed for the request body.", ValidationProblemExample());
                break;

            case "GetAllProducts":
                SetJsonResponse(operation, "200", "Current product catalog with live stock quantities.", ProductListExample());
                break;

            case "GetProductById":
                SetJsonResponse(operation, "200", "Product found.", ProductExample());
                SetJsonResponse(operation, "404", "No product exists for the supplied ID.", ProductNotFoundExample());
                break;

            case "AdjustStock":
                SetJsonRequestExample(operation, AdjustStockRequestExample());
                SetJsonResponse(operation, "200", "Stock quantity updated successfully.", AdjustedProductExample());
                SetJsonResponse(operation, "400", "Validation failed for the request body.", ValidationProblemExample());
                SetJsonResponse(operation, "404", "No product exists for the supplied ID.", ProductNotFoundExample());
                break;
        }
    }

    private static void SetJsonRequestExample(OpenApiOperation operation, JsonNode example)
    {
        if (operation.RequestBody?.Content is null)
        {
            return;
        }

        if (operation.RequestBody.Content.TryGetValue("application/json", out var mediaType))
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

    private static JsonObject CreateProductRequestExample()
    {
        return new JsonObject
        {
            ["name"] = "Wireless Headphones",
            ["price"] = 79.99,
            ["initialStock"] = 250
        };
    }

    private static JsonObject AdjustStockRequestExample()
    {
        return new JsonObject
        {
            ["newQuantity"] = 500
        };
    }

    private static JsonArray ProductListExample()
    {
        return new JsonArray
        {
            ProductExample(),
            new JsonObject
            {
                ["id"] = "6d67631d-0bc2-4d85-84cc-f62f21179ca2",
                ["name"] = "Portable Speaker",
                ["price"] = 49.5,
                ["stockQuantity"] = 18,
                ["createdAt"] = "2026-04-06T18:15:00Z",
                ["updatedAt"] = "2026-04-06T21:03:00Z"
            }
        };
    }

    private static JsonObject ProductExample()
    {
        return new JsonObject
        {
            ["id"] = "b665d877-4b56-4f77-aeca-6f8e4faf3ee0",
            ["name"] = "Wireless Headphones",
            ["price"] = 79.99,
            ["stockQuantity"] = 250,
            ["createdAt"] = "2026-04-06T17:42:00Z",
            ["updatedAt"] = "2026-04-06T17:42:00Z"
        };
    }

    private static JsonObject AdjustedProductExample()
    {
        return new JsonObject
        {
            ["id"] = "b665d877-4b56-4f77-aeca-6f8e4faf3ee0",
            ["name"] = "Wireless Headphones",
            ["price"] = 79.99,
            ["stockQuantity"] = 500,
            ["createdAt"] = "2026-04-06T17:42:00Z",
            ["updatedAt"] = "2026-04-06T22:10:00Z"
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
                ["name"] = new JsonArray
                {
                    "The Name field is required."
                }
            }
        };
    }

    private static JsonObject ProductNotFoundExample()
    {
        return new JsonObject
        {
            ["type"] = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            ["title"] = "Product not found",
            ["status"] = 404,
            ["detail"] = "Product '11111111-1111-1111-1111-111111111111' not found."
        };
    }
}

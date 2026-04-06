using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.InventoryService.API.Models.Requests;
using SagaFlow.InventoryService.Application.Commands.AdjustStock;
using SagaFlow.InventoryService.Application.Commands.CreateProduct;
using SagaFlow.InventoryService.Application.DTOs;
using SagaFlow.InventoryService.Application.Queries.GetAllProducts;
using SagaFlow.InventoryService.Application.Queries.GetProductById;
using SagaFlow.InventoryService.Domain.Exceptions;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.InventoryService.API.Controllers;

/// <summary>
/// Manages products and their stock levels.
/// Stock reservation and release are performed automatically by the Saga Orchestrator
/// via RabbitMQ — these endpoints are for product management and monitoring only.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IMediator mediator, ILogger<ProductsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>Create a new product with initial stock.</summary>
    /// <remarks>
    /// The product becomes immediately available for Saga-driven order reservations.
    ///
    ///     POST /api/products
    ///     {
    ///         "name": "Wireless Headphones",
    ///         "price": 79.99,
    ///         "initialStock": 250
    ///     }
    /// </remarks>
    [HttpPost]
    [SwaggerOperation(Summary = "Create a product", OperationId = "CreateProduct", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateProduct(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var productId = await _mediator.Send(
            new CreateProductCommand(request.Name, request.Price, request.InitialStock),
            cancellationToken);

        var product = await _mediator.Send(new GetProductByIdQuery(productId), cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { id = productId }, product);
    }

    /// <summary>List all products with their current real-time stock levels.</summary>
    /// <remarks>
    /// Stock levels reflect all reservations made by active Sagas.
    /// A product with StockQuantity = 0 means all stock has been reserved or the product is out of stock.
    /// </remarks>
    [HttpGet]
    [SwaggerOperation(Summary = "List all products", OperationId = "GetAllProducts", Tags = ["Products"])]
    [ProducesResponseType(typeof(IReadOnlyList<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllProducts(CancellationToken cancellationToken)
    {
        var products = await _mediator.Send(new GetAllProductsQuery(), cancellationToken);
        return Ok(products);
    }

    /// <summary>Get a product by ID.</summary>
    /// <remarks>
    /// Returns the latest persisted product snapshot, including the current stock quantity.
    /// Use this after placing orders to verify whether inventory was reserved or released.
    /// </remarks>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Get product by ID", OperationId = "GetProductById", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var product = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);

        return product is null
            ? NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = $"Product '{id}' not found.",
                Status = StatusCodes.Status404NotFound
            })
            : Ok(product);
    }

    /// <summary>Manually set the absolute stock quantity for a product.</summary>
    /// <remarks>
    /// This is an admin/testing operation — it bypasses the Saga and directly overrides stock.
    /// Use this to set up initial stock levels or correct stock after a data issue.
    /// It does NOT affect active Saga reservations.
    ///
    ///     PUT /api/products/{id}/stock
    ///     { "newQuantity": 500 }
    /// </remarks>
    [HttpPut("{id:guid}/stock")]
    [SwaggerOperation(Summary = "Adjust stock (admin)", OperationId = "AdjustStock", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _mediator.Send(new AdjustStockCommand(id, request.NewQuantity), cancellationToken);
        }
        catch (ProductNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = $"Product '{id}' not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var product = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);
        return Ok(product);
    }
}

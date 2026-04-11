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

        [HttpGet]
    [SwaggerOperation(Summary = "List all products", OperationId = "GetAllProducts", Tags = ["Products"])]
    [ProducesResponseType(typeof(IReadOnlyList<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllProducts(CancellationToken cancellationToken)
    {
        var products = await _mediator.Send(new GetAllProductsQuery(), cancellationToken);
        return Ok(products);
    }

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

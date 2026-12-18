using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SyriaShop.Application;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Orders;
using SyriaShop.Domain;

namespace SyriaShop.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public sealed class OrdersController(IOrderService orderService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        var result = await orderService.CheckoutAsync(currentUser.UserId, request, cancellationToken);

        return CreatedAtAction(nameof(GetOrderDetail), new { orderId = result.Id }, result);
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(PagedResponse<OrderListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCustomerOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await orderService.GetCustomerOrdersAsync(currentUser.UserId, page, pageSize, cancellationToken);

        return Ok(result);
    }

    [HttpGet("{orderId:guid}")]
    [Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderDetail(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await orderService.GetOrderDetailAsync(orderId, currentUser.UserId, currentUser.IsAdmin, cancellationToken);

        return Ok(result);
    }

    [HttpPost("{orderId:guid}/cancel")]
    [Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await orderService.CancelOrderAsync(orderId, currentUser.UserId, currentUser.IsAdmin, cancellationToken);

        return Ok(result);
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResponse<OrderListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AdminGetOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] OrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        var result = await orderService.AdminGetOrdersAsync(page, pageSize, status, cancellationToken);

        return Ok(result);
    }

    [HttpGet("admin/{orderId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdminGetOrderDetail(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await orderService.AdminGetOrderDetailAsync(orderId, cancellationToken);

        return Ok(result);
    }

    [HttpPut("admin/{orderId:guid}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AdminUpdateStatus(Guid orderId, [FromBody] AdminUpdateOrderStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await orderService.AdminUpdateStatusAsync(orderId, request, cancellationToken);

        return Ok(result);
    }
}

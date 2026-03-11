using Microsoft.AspNetCore.Mvc;
using OrdersAPI.Services;

[ApiController]          // tells .NET this class handles API requests
[Route("api/orders")]    // all endpoints in this class start with /api/orders
public class OrdersController : ControllerBase
{
    private readonly IOrderService _service; // controller talks to service, not DB directly

    // Constructor — service is injected automatically by .NET
    public OrdersController(IOrderService service) => _service = service;

    // GET /api/orders                          → all orders
    // GET /api/orders?status=Pending           → filtered by status
    // GET /api/orders?customer=John            → filtered by name
    // GET /api/orders?minAmount=400            → filtered by amount
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,      // optional filter from URL ?status=...
        [FromQuery] string? customer,    // optional filter from URL ?customer=...
        [FromQuery] decimal? minAmount)  // optional filter from URL ?minAmount=...
        => Ok(await _service.GetAllAsync(status, customer, minAmount)); // 200 OK + data

    // GET /api/orders/1  → get order with ID 1
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await _service.GetByIdAsync(id);
        return order is null ? NotFound() : Ok(order); // 404 if not found, 200 if found
    }

    // POST /api/orders  → create a new order
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto) // reads JSON from request body
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created); // 201 Created + new order
    }

    // PATCH /api/orders/1/status  → update status of order 1
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
    {
        await _service.UpdateStatusAsync(id, status);
        return NoContent(); // 204 — success but nothing to return
    }

    // DELETE /api/orders/1  → delete order 1
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return NoContent(); // 204 — success but nothing to return
    }
}
using OrdersAPI.Repositories;
namespace OrdersAPI.Services;

// CONTRACT — what business operations are available
public interface IOrderService
{
    Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount);
    Task<OrderDto?> GetByIdAsync(int id);
    Task<OrderDto> CreateAsync(CreateOrderDto dto);
    Task UpdateStatusAsync(int id, string status);
    Task DeleteAsync(int id);
}

// SERVICE — sits between Controller and Repository
// Its job: apply business rules before hitting the database
public class OrderService : IOrderService
{
    private readonly IOrderRepository _repo; // we talk to DB through repository, not directly

    // Constructor — repository is injected automatically by .NET
    public OrderService(IOrderRepository repo) => _repo = repo;

    // Just pass through to repository — no special logic needed here
    public Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount)
        => _repo.GetAllAsync(status, customer, minAmount);

    // Just pass through to repository
    public Task<OrderDto?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    // BUSINESS RULE: an order must have at least one item
    public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
    {
        // Check before saving — if no items, reject the request
        if (dto.Items == null || dto.Items.Count == 0)
            throw new Exception("Order must have at least one item.");

        var id = await _repo.CreateAsync(dto);      // save to DB, get new ID
        return (await _repo.GetByIdAsync(id))!;     // fetch and return the saved order
    }

    // Just pass through to repository
    public Task UpdateStatusAsync(int id, string status) => _repo.UpdateStatusAsync(id, status);

    // Just pass through to repository
    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
}
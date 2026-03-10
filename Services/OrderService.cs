using OrdersAPI.Repositories;
namespace OrdersAPI.Services;

public interface IOrderService
{
    Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount);
    Task<OrderDto?> GetByIdAsync(int id);
    Task<OrderDto> CreateAsync(CreateOrderDto dto);
    Task UpdateStatusAsync(int id, string status);
    Task DeleteAsync(int id);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repo;
    public OrderService(IOrderRepository repo) => _repo = repo;

    public Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount)
        => _repo.GetAllAsync(status, customer, minAmount);

    public Task<OrderDto?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
    {
        if (dto.Items == null || dto.Items.Count == 0)
            throw new Exception("Order must have at least one item.");

        var id = await _repo.CreateAsync(dto);
        return (await _repo.GetByIdAsync(id))!;
    }

    public Task UpdateStatusAsync(int id, string status) => _repo.UpdateStatusAsync(id, status);
    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
}
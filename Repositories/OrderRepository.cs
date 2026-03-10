using Microsoft.Data.SqlClient;

namespace OrdersAPI.Repositories;

public interface IOrderRepository
{
    Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount);
    Task<OrderDto?> GetByIdAsync(int id);
    Task<int> CreateAsync(CreateOrderDto dto);
    Task UpdateStatusAsync(int id, string status);
    Task DeleteAsync(int id);
}

public class OrderRepository : IOrderRepository
{
    private readonly string _conn;
    public OrderRepository(IConfiguration config) =>
        _conn = config.GetConnectionString("Default")!;

    public async Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount)
    {
        var where = "WHERE 1=1";
        if (status != null)    where += " AND o.Status = @Status";
        if (customer != null)  where += " AND o.CustomerName LIKE @Customer";
        if (minAmount != null) where += " AND o.TotalAmount >= @MinAmount";

        var sql = $@"
            SELECT o.Id, o.CustomerName, o.Status, o.CreatedAt, o.TotalAmount,
                   i.Id ItemId, i.ProductName, i.Quantity, i.UnitPrice
            FROM Orders o
            LEFT JOIN OrderItems i ON i.OrderId = o.Id
            {where}
            ORDER BY o.CreatedAt DESC";

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn);

        if (status != null)    cmd.Parameters.AddWithValue("@Status",    status);
        if (customer != null)  cmd.Parameters.AddWithValue("@Customer",  $"%{customer}%");
        if (minAmount != null) cmd.Parameters.AddWithValue("@MinAmount", minAmount);

        var orders = new Dictionary<int, OrderDto>();
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            var id = (int)r["Id"];
            if (!orders.ContainsKey(id))
                orders[id] = new OrderDto(id, (string)r["CustomerName"],
                    (string)r["Status"], (DateTime)r["CreatedAt"], (decimal)r["TotalAmount"], new());

            if (r["ItemId"] != DBNull.Value)
                orders[id].Items.Add(new OrderItemDto(
                    (int)r["ItemId"], (string)r["ProductName"],
                    (int)r["Quantity"], (decimal)r["UnitPrice"]));
        }
        return orders.Values.ToList();
    }

    public async Task<OrderDto?> GetByIdAsync(int id)
{
    var sql = @"
        SELECT o.Id, o.CustomerName, o.Status, o.CreatedAt, o.TotalAmount,
               i.Id ItemId, i.ProductName, i.Quantity, i.UnitPrice
        FROM Orders o
        LEFT JOIN OrderItems i ON i.OrderId = o.Id
        WHERE o.Id = @Id";

    using var conn = new SqlConnection(_conn);
    await conn.OpenAsync();
    using var cmd = new SqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@Id", id);

    OrderDto? order = null;
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
    {
        if (order == null)
            order = new OrderDto(
                (int)r["Id"], (string)r["CustomerName"],
                (string)r["Status"], (DateTime)r["CreatedAt"],
                (decimal)r["TotalAmount"], new());

        if (r["ItemId"] != DBNull.Value)
            order.Items.Add(new OrderItemDto(
                (int)r["ItemId"], (string)r["ProductName"],
                (int)r["Quantity"], (decimal)r["UnitPrice"]));
    }
    return order;
}

    public async Task<int> CreateAsync(CreateOrderDto dto)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        var total = dto.Items.Sum(i => i.Quantity * i.UnitPrice);

        var cmd = new SqlCommand(
            "INSERT INTO Orders (CustomerName, TotalAmount) OUTPUT INSERTED.Id VALUES (@Name, @Total)",
            conn, tx);
        cmd.Parameters.AddWithValue("@Name",  dto.CustomerName);
        cmd.Parameters.AddWithValue("@Total", total);
        var newId = (int)(await cmd.ExecuteScalarAsync())!;

        foreach (var item in dto.Items)
        {
            var c = new SqlCommand(
                "INSERT INTO OrderItems (OrderId, ProductName, Quantity, UnitPrice) VALUES (@OId,@P,@Q,@U)",
                conn, tx);
            c.Parameters.AddWithValue("@OId", newId);
            c.Parameters.AddWithValue("@P",   item.ProductName);
            c.Parameters.AddWithValue("@Q",   item.Quantity);
            c.Parameters.AddWithValue("@U",   item.UnitPrice);
            await c.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return newId;
    }

    public async Task UpdateStatusAsync(int id, string status)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand("UPDATE Orders SET Status=@S WHERE Id=@Id", conn);
        cmd.Parameters.AddWithValue("@S",  status);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand("DELETE FROM Orders WHERE Id=@Id", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }
}
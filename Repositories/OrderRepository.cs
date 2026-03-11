using Microsoft.Data.SqlClient; // gives us SqlConnection to talk to SQL Server

namespace OrdersAPI.Repositories;

// This is the CONTRACT — it says what database operations are available
// Think of it as a menu of what the repository can do
public interface IOrderRepository
{
    Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount); // get all orders (with filters)
    Task<OrderDto?> GetByIdAsync(int id);         // get one order by its ID
    Task<int> CreateAsync(CreateOrderDto dto);    // save a new order, return its new ID
    Task UpdateStatusAsync(int id, string status);// change order status eg: Pending → Shipped
    Task DeleteAsync(int id);                     // remove an order
}

// This is the ACTUAL IMPLEMENTATION — it does the real SQL work
public class OrderRepository : IOrderRepository
{
    private readonly string _conn; // stores the connection string (address of our database)

    // Constructor — runs when this class is created
    // IConfiguration reads from appsettings.json automatically
    public OrderRepository(IConfiguration config) =>
        _conn = config.GetConnectionString("Default")!; // grab the DB address from appsettings.json

    // ── GET ALL ORDERS (with optional filters) ─────────────────────────
    public async Task<List<OrderDto>> GetAllAsync(string? status, string? customer, decimal? minAmount)
    {
        // Start with a base condition that's always true
        // We'll add more conditions depending on what filters are passed
        var where = "WHERE 1=1";
        if (status != null)    where += " AND o.Status = @Status";       // filter by status if provided
        if (customer != null)  where += " AND o.CustomerName LIKE @Customer"; // filter by name if provided
        if (minAmount != null) where += " AND o.TotalAmount >= @MinAmount";   // filter by amount if provided

        // The SQL query — joins Orders and OrderItems together
        // LEFT JOIN means: give me the order even if it has no items
        var sql = $@"
            SELECT o.Id, o.CustomerName, o.Status, o.CreatedAt, o.TotalAmount,
                   i.Id ItemId, i.ProductName, i.Quantity, i.UnitPrice
            FROM Orders o
            LEFT JOIN OrderItems i ON i.OrderId = o.Id
            {where}
            ORDER BY o.CreatedAt DESC"; // newest orders first

        using var conn = new SqlConnection(_conn); // create connection to DB
        await conn.OpenAsync();                    // open the connection
        using var cmd = new SqlCommand(sql, conn); // prepare the SQL command

        // Add the actual values for the filters (prevents SQL injection)
        if (status != null)    cmd.Parameters.AddWithValue("@Status",    status);
        if (customer != null)  cmd.Parameters.AddWithValue("@Customer",  $"%{customer}%"); // % means "contains"
        if (minAmount != null) cmd.Parameters.AddWithValue("@MinAmount", minAmount);

        // Dictionary to group items under their order
        // Key = OrderId, Value = OrderDto with its items
        var orders = new Dictionary<int, OrderDto>();

        using var r = await cmd.ExecuteReaderAsync(); // run the query, get results
        while (await r.ReadAsync()) // loop through each row returned
        {
            var id = (int)r["Id"]; // get the order ID from current row

            // If we haven't seen this order before, create it
            if (!orders.ContainsKey(id))
                orders[id] = new OrderDto(id, (string)r["CustomerName"],
                    (string)r["Status"], (DateTime)r["CreatedAt"], (decimal)r["TotalAmount"], new());

            // If this row has an item, add it to the order's item list
            if (r["ItemId"] != DBNull.Value) // DBNull means the column is empty/null
                orders[id].Items.Add(new OrderItemDto(
                    (int)r["ItemId"], (string)r["ProductName"],
                    (int)r["Quantity"], (decimal)r["UnitPrice"]));
        }

        return orders.Values.ToList(); // return all orders as a list
    }

    // ── GET ONE ORDER BY ID ────────────────────────────────────────────
    public async Task<OrderDto?> GetByIdAsync(int id)
    {
        // Same query as GetAll but filtered to one specific order
        var sql = @"
            SELECT o.Id, o.CustomerName, o.Status, o.CreatedAt, o.TotalAmount,
                   i.Id ItemId, i.ProductName, i.Quantity, i.UnitPrice
            FROM Orders o
            LEFT JOIN OrderItems i ON i.OrderId = o.Id
            WHERE o.Id = @Id"; // only get the order with this ID

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id); // pass the ID safely

        OrderDto? order = null; // start with no order found
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            // Create the order object only once (first row)
            if (order == null)
                order = new OrderDto(
                    (int)r["Id"], (string)r["CustomerName"],
                    (string)r["Status"], (DateTime)r["CreatedAt"],
                    (decimal)r["TotalAmount"], new());

            // Keep adding items from each row
            if (r["ItemId"] != DBNull.Value)
                order.Items.Add(new OrderItemDto(
                    (int)r["ItemId"], (string)r["ProductName"],
                    (int)r["Quantity"], (decimal)r["UnitPrice"]));
        }

        return order; // returns null if order not found
    }

    // ── CREATE A NEW ORDER ─────────────────────────────────────────────
    public async Task<int> CreateAsync(CreateOrderDto dto)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction(); // start a transaction
        // Transaction means: if anything fails, NOTHING gets saved (all or nothing)

        // Calculate total bill = sum of (quantity × price) for all items
        var total = dto.Items.Sum(i => i.Quantity * i.UnitPrice);

        // Insert into Orders table
        // OUTPUT INSERTED.Id = return the new ID that was auto-generated
        var cmd = new SqlCommand(
            "INSERT INTO Orders (CustomerName, TotalAmount) OUTPUT INSERTED.Id VALUES (@Name, @Total)",
            conn, tx); // tx = run this inside the transaction
        cmd.Parameters.AddWithValue("@Name",  dto.CustomerName);
        cmd.Parameters.AddWithValue("@Total", total);
        var newId = (int)(await cmd.ExecuteScalarAsync())!; // get the new order's ID

        // Loop through each item and insert it into OrderItems table
        foreach (var item in dto.Items)
        {
            var c = new SqlCommand(
                "INSERT INTO OrderItems (OrderId, ProductName, Quantity, UnitPrice) VALUES (@OId,@P,@Q,@U)",
                conn, tx);
            c.Parameters.AddWithValue("@OId", newId);       // link item to the order
            c.Parameters.AddWithValue("@P",   item.ProductName);
            c.Parameters.AddWithValue("@Q",   item.Quantity);
            c.Parameters.AddWithValue("@U",   item.UnitPrice);
            await c.ExecuteNonQueryAsync(); // run but don't expect a return value
        }

        await tx.CommitAsync(); // everything worked — save it all to DB
        return newId;           // return the new order's ID
    }

    // ── UPDATE ORDER STATUS ────────────────────────────────────────────
    public async Task UpdateStatusAsync(int id, string status)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "UPDATE Orders SET Status=@S WHERE Id=@Id", conn); // change status for this order
        cmd.Parameters.AddWithValue("@S",  status);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(); // run the update
    }

    // ── DELETE AN ORDER ────────────────────────────────────────────────
    public async Task DeleteAsync(int id)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "DELETE FROM Orders WHERE Id=@Id", conn); // delete this order
        // OrderItems get deleted automatically because of ON DELETE CASCADE in SQL
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }
}
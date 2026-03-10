public record OrderDto(int Id, string CustomerName, string Status,
    DateTime CreatedAt, decimal TotalAmount, List<OrderItemDto> Items);

public record OrderItemDto(int Id, string ProductName, int Quantity, decimal UnitPrice);

public record CreateOrderDto(string CustomerName, List<CreateItemDto> Items);

public record CreateItemDto(string ProductName, int Quantity, decimal UnitPrice);
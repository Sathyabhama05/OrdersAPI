// DTO = Data Transfer Object
// These are simple containers that define WHAT we send to the user
// We don't expose raw database tables directly

// This is what we SEND BACK when someone asks for an order
public record OrderDto(int Id, string CustomerName, string Status,
    DateTime CreatedAt, decimal TotalAmount, List<OrderItemDto> Items);
// This is what each ITEM inside an order looks like
public record OrderItemDto(int Id, string ProductName, int Quantity, decimal UnitPrice);
// This is what the USER SENDS when creating a new order
public record CreateOrderDto(string CustomerName, List<CreateItemDto> Items);
// This is what each item looks like when user creates an order
public record CreateItemDto(string ProductName, int Quantity, decimal UnitPrice);
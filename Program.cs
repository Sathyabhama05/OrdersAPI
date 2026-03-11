using OrdersAPI.Services;
using OrdersAPI.Repositories;

var builder = WebApplication.CreateBuilder(args); // create the app

builder.Services.AddControllers(); // tell app we're using controllers

// DEPENDENCY INJECTION
// When someone asks for IOrderRepository, give them OrderRepository
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
// When someone asks for IOrderService, give them OrderService
builder.Services.AddScoped<IOrderService, OrderService>();
// Scoped = create one instance per HTTP request, destroy after request is done

var app = builder.Build(); // build the app with above settings

app.MapControllers(); // activate all controllers so they can receive requests

app.Run(); // start the server and keep listening for requests
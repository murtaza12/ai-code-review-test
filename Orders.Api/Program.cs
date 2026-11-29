using Microsoft.EntityFrameworkCore;
using Orders.Api.Notifications;
using Orders.Api.Payments;
using Orders.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Orders")));
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<INotificationService, LoggingNotificationService>();
builder.Services.AddHttpClient<IPaymentGateway, PaymentGatewayClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Payments:BaseUrl"]!));

var app = builder.Build();

app.MapControllers();

app.Run();

using MassTransit;
using Udemy.Invoice.API.Consumers;
using Udemy.Invoice.API.Services;
using Udemy.Invoice.API.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddUserSecrets<Program>(optional: true);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EmailSettings Options Pattern
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

// Email Service
builder.Services.AddScoped<IEmailService, EmailService>();

var rabbitMqHost = builder.Configuration["RabbitMQUrl"] ?? "localhost";
var rabbitMqPort = ushort.TryParse(builder.Configuration["RabbitMQPort"], out var parsedRabbitMqPort)
    ? parsedRabbitMqPort
    : (ushort)5672;

// MassTransit + RabbitMQ
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<InvoiceRequestedConsumer>();
    
    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitMqUser = builder.Configuration["RabbitMQUser"] ?? "guest";
        var rabbitMqPass = builder.Configuration["RabbitMQPassword"] ?? "guest";
        var rabbitMqVHost = builder.Configuration["RabbitMQVirtualHost"] ?? (rabbitMqUser != "guest" ? rabbitMqUser : "/");
        cfg.Host(rabbitMqHost, rabbitMqPort, rabbitMqVHost, host =>
        {
            host.Username(rabbitMqUser);
            host.Password(rabbitMqPass);
        });
        
        cfg.ReceiveEndpoint("invoice-requested-service", e =>
        {
            e.ConfigureConsumer<InvoiceRequestedConsumer>(context);
        });
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();


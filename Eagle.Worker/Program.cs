using Eagle.Worker.Consumers;
using Eagle.Worker.Messaging.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<OrderCreatedConsumer>();

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddHostedService<OrderCreatedConsumer>();

var host = builder.Build();

host.Run();
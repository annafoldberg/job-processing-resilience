using Application.Workers;
using Messaging.RabbitMQ;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddHostedService<JobProcessingWorker>();

var host = builder.Build();
host.Run();
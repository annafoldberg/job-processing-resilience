using Api.Services;
using Messaging.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
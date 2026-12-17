using Api.Services;
using Messaging.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/healthz/ready");
app.MapHealthChecks("/healthz/live");

app.Run();
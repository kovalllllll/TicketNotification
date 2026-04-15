using Microsoft.OpenApi;
using TicketNotification.API.Middleware;
using TicketNotification.Application.Abstractions;
using TicketNotification.Application.Services;
using TicketNotification.Infrastructure.Gateways;
using TicketNotification.Infrastructure.Persistence;

namespace TicketNotification.API;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();

        // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Ticket Notification API",
                Version = "v1",
                Description = "Creates support tickets and dispatches multi-channel " +
                              "(Email / SMS / Push) notifications with automatic retry."
            });

            // Wire up XML comments so Swagger renders <summary> and <response> docs.
            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath);
        });

        builder.Services.AddSingleton<ITicketRepository, InMemoryTicketRepository>();
        builder.Services.AddSingleton<INotificationGateway, DummyNotificationGateway>();
        builder.Services.AddScoped<ITicketNotificationService, TicketNotificationService>();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(ui =>
            {
                ui.SwaggerEndpoint("/swagger/v1/swagger.json", "Ticket Notification API v1");
                ui.RoutePrefix = string.Empty; // Swagger UI at https://localhost:{port}/
            });
        }

        app.UseExceptionHandler();
        app.UseHttpsRedirection();
        app.MapControllers();

        app.Run();
    }
}
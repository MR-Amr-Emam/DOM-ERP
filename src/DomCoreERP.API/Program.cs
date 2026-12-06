using System.Threading.RateLimiting;

using DomCoreERP.API.ExtensionsMethod;
using DomCoreERP.API.MiddleWares;
using DomCoreERP.Core.Config;
using DomCoreERP.Core.Entities.Email;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        
        builder.Services.Configure<SeedSettings>(builder.Configuration.GetSection("Seed"));
        builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JWT"));
        
        builder.Host.UseSerilog((context, configuration) =>
            configuration.ReadFrom.Configuration(context.Configuration));
        
        builder.Services.AddApplicationServices(
            builder.Configuration.GetConnectionString("DefaultConnection")??""
            );


        builder.Services.AddJwtServices();
        
        
        builder.Services.AddControllers().AddJsonOptions(options =>
        {
            // Add the converter to use string names for all enums
            options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        });
        
        builder.Services.AddSwaggerGen();
        builder.Services.AddSwaggerAdvanced("DOM-ERP-API");
        
        
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("My Policy", options =>
            {
                options.AllowAnyHeader();
                options.AllowAnyMethod();
                options.WithOrigins(builder.Configuration["FrontBaseUrl"]??""); // URL for The FrontEnd
                options.AllowCredentials(); // for SignalR
            });
        });

      
        
        builder.Services.AddRateLimiter(options =>
        {
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                await context.HttpContext.Response.WriteAsJsonAsync(new { Message = "Too many requests" });
            };
            
            options.AddPolicy("Global", context =>
            {
                string userId = context.Connection.RemoteIpAddress?.ToString()??"unknown";
                
                return RateLimitPartition.GetFixedWindowLimiter(
                    userId,
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 80,            
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 10,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

            options.AddPolicy("Strict", context =>
            {
                string userId = context.Connection.RemoteIpAddress?.ToString()??"unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    userId,
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });
            
        });
        
        
        var app = builder.Build();
        
// Retry DB connection — SQL Server container may not be TCP-ready
// the instant its healthcheck passes. Retry up to 30 times (2.5 min).
var startupAttempts = 0;
while (true)
{
    try
    {
        await app.UpdateDatabaseAsync();
        break;
    }
    catch (Exception ex) when (
        startupAttempts < 30 &&
        (ex.Message.Contains("Could not open a connection") ||
         ex.Message.Contains("network-related") ||
         ex.Message.Contains("Login failed")))
    {
        startupAttempts++;
        Console.WriteLine(
            $"[STARTUP] DB not ready (attempt {startupAttempts}/30): {ex.Message}");
        await Task.Delay(TimeSpan.FromSeconds(5));
    }
}
        app.UseMiddleware<ExceptionMiddleWare>(); // custom MiddleWare

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
            app.MapOpenApi();
        }
        
        app.UseCors("My Policy");
        app.UseStaticFiles();

        app.UseRateLimiter();
        
        app.UseStatusCodePagesWithReExecute("/error/{0}");
        
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        
        await app.RunAsync();
    }
}


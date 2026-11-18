using Microsoft.OpenApi.Models;

namespace DomCoreERP.API.ExtensionsMethod;

public static class SwaggerExtension
{
    public static IServiceCollection AddSwaggerAdvanced(
        this IServiceCollection services,
        string title = "WEB API",
        string description = "API")
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(swagger =>
        {
            swagger.SwaggerDoc("v1", new OpenApiInfo
            {
                Version = "v1",
                Title = title,
                Description = description,
                Contact = new OpenApiContact
                {
                    Name = "Omar Abdo",
                    Email = "OmarRadwan10a@gmail.com"
                }
            });

            // ── Bearer token ──
            swagger.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter 'Bearer' [space] and the JWT. Example: \"Bearer eyJ...\""
            });

            // ── SuperAdmin workspace header ──  (NEW)
            swagger.AddSecurityDefinition("X-Company-Id", new OpenApiSecurityScheme
            {
                Name = "X-Company-Id",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Description = "SuperAdmin only — enter a company GUID to scope all requests " +
                              "to that company. Leave empty to see all companies."
            });

            // ── Make both apply globally ──
            swagger.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    new string[] { }
                },
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "X-Company-Id" }
                    },
                    new string[] { }
                }
            });
        });

        return services;
    }
}
using System.Text;
using System.Text.Json;
using DomCoreERP.Core.Config;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DomCoreERP.API.ExtensionsMethod;

public static class JWTServiceExtensions
{
    public static IServiceCollection AddJwtServices(this IServiceCollection services)
    {
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>, IOptions<JsonOptions>>((options, jwtOpts, jsonOpts) =>
            {
                var s = jwtOpts.Value;
                var json = jsonOpts.Value.JsonSerializerOptions;

                options.SaveToken = true;
                options.RequireHttpsMetadata = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = s.IssuerIP,
                    ValidateAudience = true,
                    ValidAudience = s.AudienceIP,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(2),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(s.SecretKey)),
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        ctx.Response.StatusCode = 401;
                        ctx.Response.ContentType = "application/json";

                        var detail = ctx.AuthenticateFailure?.Message ?? "Unauthorized.";
                        await ctx.Response.WriteAsync(
                            JsonSerializer.Serialize(new ApiErrorResponse(401, detail), json));
                    },

                    OnForbidden = async ctx =>
                    {
                        ctx.Response.StatusCode = 403;
                        ctx.Response.ContentType = "application/json";
                        await ctx.Response.WriteAsync(
                            JsonSerializer.Serialize(new ApiErrorResponse(403, "Forbidden."), json));
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }
}
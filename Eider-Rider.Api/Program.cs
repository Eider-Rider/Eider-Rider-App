using System.Reflection;
using System.Security.Claims;
using System.Text;
using DispatchR.Extensions;
using Eider_Rider.Core;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddCoreServices(builder.Configuration);

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Key"])),
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PolicyNames.Admin, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(nameof(PolicyNames.Admin)));
    
    options.AddPolicy(PolicyNames.Authenticated, policy =>
        policy.RequireAuthenticatedUser());
    
    options.AddPolicy(PolicyNames.Passenger, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(nameof(PolicyNames.Passenger)));
    
    options.AddPolicy(PolicyNames.Driver, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(nameof(PolicyNames.Driver)));
});

builder.Services.AddDispatchR(options =>
    {
        options.Assemblies.Add(Assembly.Load(builder.Configuration["DispatchR:CoreAssembly"]));
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    
    app.MapGet("/", () => Results.Redirect("/scalar/v1"))
        .ExcludeFromDescription();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseHttpsRedirection();

app.Run();

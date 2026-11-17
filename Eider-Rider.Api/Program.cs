using System.Reflection;
using System.Security.Claims;
using System.Text;
using DispatchR.Extensions;
using Eider_Rider.Api.Extensions;
using Eider_Rider.Api.Utils;
using Eider_Rider.Core;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Eider_Rider.Persistence.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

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

app.MapEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    
    app.MapGet("/", () => Results.Redirect("/scalar/v1"))
        .ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<RoleEntity>>();
    
    var context = scope.ServiceProvider.GetRequiredService<EiderRiderDbContext>();
    await context.Database.MigrateAsync();
    
    await AppSeeder.SeedAsync(context, userManager, roleManager);
}

app.Run();

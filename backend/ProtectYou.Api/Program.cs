using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ProtectYou.Api.Authentication;
using ProtectYou.Api.Middleware;
using ProtectYou.Application.Claims;
using ProtectYou.Infrastructure;
using ProtectYou.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
builder.Services.AddScoped<IClaimMessagingService, ClaimMessagingService>();
builder.Services.AddSingleton<TokenIssuer>();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"])
        .AllowAnyHeader().AllowAnyMethod()));

var issuer = builder.Configuration["Jwt:Issuer"] ?? "ProtectYou";
var audience = builder.Configuration["Jwt:Audience"] ?? "ProtectYou.Workbench";
var authority = builder.Configuration["Jwt:Authority"];
var signingKeyText = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(authority) &&
    (string.IsNullOrWhiteSpace(signingKeyText) || Encoding.UTF8.GetByteCount(signingKeyText) < 32))
    throw new InvalidOperationException("Configure Jwt:Authority or a Jwt:SigningKey with at least 32 bytes.");
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(authority))
    throw new InvalidOperationException("Production must validate tokens from a configured OAuth2/OIDC authority.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = true;
    if (!string.IsNullOrWhiteSpace(authority))
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = true;
    }
    else
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKeyText!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    }
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<ProblemDetailsMiddleware>();
app.UseSerilogRequestLogging();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "ProtectYou API v1"));
    app.MapGet("/", () => Results.Redirect("/swagger/index.html"));
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await DatabaseInitializer.InitializeDevelopmentDatabaseAsync(dbContext);
}
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();

public partial class Program { }

using DotNetEnv.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Psp.Api.Auth;
using Psp.Api.Data;
using Psp.Api.Domain;
using Psp.Api.Notifications;
using Psp.Api.OpenApi;
using Psp.Api.Payments;
using Psp.Api.Services;
using Scalar.AspNetCore;
using Sep.Shared.Errors;
using Sep.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddDotNetEnv(
    Path.Combine(builder.Environment.ContentRootPath, ".env"),
    DotNetEnv.LoadOptions.NoEnvVars());

// Add services to the container.

builder.Services.AddControllers(o =>
{
    o.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    o.Filters.Add<PasswordChangeRequiredFilter>();
});
builder.Services.AddSepProblemDetails();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(o => o
    .AddDocumentTransformer<ApiKeySecuritySchemeTransformer>()
    .AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddDbContext<PspDbContext>(o => o
    .UseNpgsql(builder.Configuration.GetConnectionString("Default"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>()!)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = JwtTokenService.SigningKey(builder.Configuration),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    })
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null);

builder.Services.AddDataProtection().SetApplicationName("Psp.Api");
builder.Services.AddSingleton<NotificationSecretProtector>();

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IPasswordHasher<Admin>, PasswordHasher<Admin>>();
builder.Services.AddSingleton<IPasswordHasher<Merchant>, PasswordHasher<Merchant>>();

builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<MerchantService>();
builder.Services.AddScoped<TransactionCompletion>();
builder.Services.AddScoped<BankNotificationService>();
builder.Services.AddHostedService<TransactionExpiryJob>();

builder.Services.AddHttpClient(MerchantNotificationSender.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(10))
    .AddHttpMessageHandler(() => new HmacSigningHandler(request =>
        request.Options.TryGetValue(MerchantNotificationSender.SecretOption, out var secret)
            ? secret
            : throw new InvalidOperationException("Notification request has no merchant secret.")));
builder.Services.AddHostedService<MerchantNotificationSender>();
builder.Services.AddScoped<PaymentMethodProviderRegistry>();
builder.Services.AddScoped<IPaymentMethodProvider, QrProvider>();
builder.Services.AddScoped<IPaymentMethodProvider, CardProvider>();

builder.Services.AddHttpClient<BankClient>(c =>
    {
        c.BaseAddress = new Uri(builder.Configuration["Bank:BaseUrl"]!);
        c.Timeout = TimeSpan.FromSeconds(10);
    })
    .AddHttpMessageHandler(() => new HmacSigningHandler(_ => builder.Configuration["Bank:HmacSecret"]
        ?? throw new InvalidOperationException("Bank:HmacSecret not found in the .env file of Psp.Api.")));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
if(app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference();

    using (var scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<PspDbContext>().Database.MigrateAsync();
    }

    await DbSeeder.SeedAsync(app.Services);
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

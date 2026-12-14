using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Bank.Api.Cards;
using Bank.Api.Data;
using Bank.Api.ExchangeRates;
using Bank.Api.Mobile;
using Bank.Api.OpenApi;
using DotNetEnv.Configuration;
using Scalar.AspNetCore;
using Sep.Shared.Errors;
using Sep.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddDotNetEnv(
    Path.Combine(builder.Environment.ContentRootPath, ".env"),
    DotNetEnv.LoadOptions.NoEnvVars());

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSepProblemDetails();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddDbContext<BankDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
        .UseSnakeCaseNamingConvention());
builder.Services.AddSingleton<CardHasher>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PaymentRequestService>();
builder.Services.AddScoped<CardPaymentService>();
builder.Services.AddSingleton<CardNotificationSender>();
builder.Services.AddHostedService<CardPaymentExpiryWorker>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = MobileTokenService.SigningKey(builder.Configuration),
            NameClaimType = "name",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddSingleton<IPasswordHasher<BankCustomer>, PasswordHasher<BankCustomer>>();
builder.Services.AddSingleton<MobileTokenService>();
builder.Services.AddScoped<MobileAccountService>();
builder.Services.AddScoped<QrPaymentService>();
builder.Services.AddSingleton<QrNotificationSender>();
builder.Services.AddHttpClient(QrNotificationSender.HttpClientName, c =>
    {
        c.BaseAddress = new Uri(builder.Configuration["Psp:BaseUrl"]!);
        c.Timeout = TimeSpan.FromSeconds(10);
    })
    .AddHttpMessageHandler(() => new HmacSigningHandler(_ => builder.Configuration["Bank:HmacSecret"]
        ?? throw new InvalidOperationException("Bank:HmacSecret not found in the .env file of Bank.Api.")));

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>()!)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<ExchangeRateService>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ExchangeRates:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
    var cardHasher = scope.ServiceProvider.GetRequiredService<CardHasher>();
    await db.Database.MigrateAsync();
    await BankDemoSeeder.SeedAsync(db, cardHasher);
    await MobileDemoSeeder.SeedAsync(db,
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<BankCustomer>>(), app.Configuration);
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

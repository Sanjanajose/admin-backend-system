using COMCOWEBSHOP.Services;
using DAL.DataContext;
using DAL.Entities;
using DAL.Functions;
using DAL.Interfaces;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.IO;
using System.Globalization;


var builder = WebApplication.CreateBuilder(args);

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHttpClient();   // add this

builder.Services.AddHttpClient("PriceListApi", c =>
{
    c.BaseAddress = new Uri("http://192.168.1.29:8000"); 
    c.Timeout = TimeSpan.FromMinutes(10);
});

// Register the background queue services
builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
builder.Services.AddHostedService<QueuedHostedService>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "COMCOWEBSHOP API",
        Version = "v1",
        Description = "API for COMCOWEBSHOP with JWT Authentication"
    });

    // Add JWT Bearer authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below.\nExample: \"Bearer 12345abcdef\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


// Add service and create Policy with options

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        builder => builder.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

builder.Services.AddDbContext<DBContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
         sqlServerOptionsAction: sqlOptions =>
         {
             sqlOptions.EnableRetryOnFailure(maxRetryCount:10,maxRetryDelay:TimeSpan.FromSeconds(30),errorNumbersToAdd:null);
         }
        );

});

// Scoped Services
builder.Services.AddScoped<ILogging, LoggingFunction>();
builder.Services.AddScoped<LoggingLogic>();
builder.Services.AddScoped<RolesAbilitiesLogic>();
builder.Services.AddScoped<IOrders, OrdersFunction>();
builder.Services.AddScoped<OrdersLogic>();
builder.Services.AddScoped<IFreightSettings, FreightSettingsFunctions>();
builder.Services.AddScoped<FreightSettingsLogic>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IDownloadDocument, DownloadDocumentFunction>();
builder.Services.AddScoped<DownloadDocumentLogic>();
builder.Services.AddScoped<ITranslation, TranslationFunction>();
builder.Services.AddScoped<TranslationLogic>();
builder.Services.AddScoped<ITranslationService, TranslationService>();
builder.Services.AddScoped<IPaymentDeliveryTermsService, PaymentDeliveryTermsService>();
builder.Services.AddScoped<INotification, NotificationFunction>();
builder.Services.AddScoped<NotificationLogic>();
builder.Services.AddScoped<IPriceListService, PriceListService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<registerLogic>();
builder.Services.AddScoped<i_register, registerFunction>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ArticlesFunctions>();
builder.Services.AddScoped<ArticlesLogic>();


//builder.Services.Configure<FormOptions>(options =>
//{
//    options.ValueLengthLimit = int.MaxValue;
//    options.MultipartBodyLengthLimit = int.MaxValue;
//    options.MultipartHeadersLengthLimit = int.MaxValue;

//});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(90);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;



});

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<FormOptions>(o =>
{
    o.ValueLengthLimit = int.MaxValue;
    o.MultipartBodyLengthLimit = int.MaxValue;
    o.MemoryBufferThreshold = int.MaxValue;
});

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!";
var issuer = jwtSettings["Issuer"] ?? "COMCOWEBSHOP";
var audience = jwtSettings["Audience"] ?? "COMCOWEBSHOP";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero,
        RequireExpirationTime = true,
        RequireSignedTokens = true
    };
    
    // Ensure invalid tokens are rejected
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            // Log authentication failures
            Console.WriteLine($"Authentication failed: {context.Exception.Message}");
            // Set the result to fail authentication
            context.Fail(context.Exception);
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            // Ensure challenge is sent for unauthorized requests
            context.HandleResponse();
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new { message = "Unauthorized. Invalid or missing token." });
            return context.Response.WriteAsync(result);
        },
        OnTokenValidated = context =>
        {
            // Log successful token validation
            var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            return Task.CompletedTask;
        },
        OnForbidden = context =>
        {
            // Handle forbidden requests
            context.Response.StatusCode = 403;
            context.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new { message = "Forbidden. Insufficient permissions." });
            return context.Response.WriteAsync(result);
        }
    };
    
    // Ensure that authentication failures result in 401
    options.SaveToken = true;
});

builder.Services.AddAuthorization(options =>
{
    // Keep fallback policy as null - endpoints must explicitly use [Authorize]
    options.FallbackPolicy = null;
});

var filesRootPath = Path.Combine(builder.Environment.ContentRootPath, "Files");
Directory.CreateDirectory(filesRootPath);
builder.Environment.WebRootPath = filesRootPath;

var app = builder.Build();

var downloadsPath = Path.Combine(Directory.GetCurrentDirectory(), "Files", "Downloads");
Directory.CreateDirectory(downloadsPath);

app.UseCors("CorsPolicy");

app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(downloadsPath),
    RequestPath = new PathString("/downloads")
});
var imagesPath = Path.Combine(Directory.GetCurrentDirectory(), "Images");
if (Directory.Exists(imagesPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(imagesPath),
        RequestPath = new PathString("/Images")
    });
}
app.Use(async (context, next) =>
{
    if (context.Request.Scheme == "http" &&
        context.Request.Path.StartsWithSegments("/swagger"))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsync("Swagger is only available over HTTPS.");
        return;
    }

    await next();
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseSwagger();
    app.UseSwaggerUI(c => {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "API V1");
    });
}

//app.UseCors(builder =>
//builder.WithOrigins("http://expo2022-001-site1.itempurl.com/"));
//builder.WithOrigins("http://localhost:4200/")
//);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();
app.MapControllers();

app.Run();
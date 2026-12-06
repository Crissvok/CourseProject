using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using UserManagement.Data;
using UserManagment.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Настройка OpenAPI с поддержкой JWT Bearer для Scalar (.NET 10)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            In = ParameterLocation.Header,
            BearerFormat = "JWT",
            Description = "Вставьте JWT токен (без слова Bearer)"
        };
        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var hasAuthorize = metadata.OfType<IAuthorizeData>().Any();
        var hasAllowAnonymous = metadata.OfType<IAllowAnonymous>().Any();

        if (hasAuthorize && !hasAllowAnonymous)
        {
            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

builder.Services.AddScoped<IUserService, UserService>();

// 1. Настройка JWT токенов авторизации
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForUserManagementCourseProject2026!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "UserManagementAPI";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "UserManagementClient";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization();

// 2. Проверяем доступность локального MySQL
bool isMySqlRunning = false;
var mySqlConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (isMySqlRunning)
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseMySQL(mySqlConnectionString!));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite("Data Source=usermanagement_db.sqlite"));
}

var app = builder.Build();

// 3. Инициализация и автоматический перенос из SQLite в MySQL
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        context.Database.EnsureCreated();

        string sqlitePath = "usermanagement_db.sqlite";
        if (isMySqlRunning && File.Exists(sqlitePath))
        {
            logger.LogInformation("[СИНХРОНИЗАЦИЯ] Обнаружен файл SQLite. Проверяем перенос данных в MySQL...");

            var sqliteOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={sqlitePath}")
                .Options;

            using (var sqliteContext = new AppDbContext(sqliteOptions))
            {
                var sqliteUsers = sqliteContext.Users.AsNoTracking().ToList();
                var existingMySqlIds = context.Users.Select(u => u.Id).ToHashSet();

                var newUsers = sqliteUsers
                    .Where(u => !existingMySqlIds.Contains(u.Id))
                    .ToList();

                if (newUsers.Any())
                {
                    using var transaction = context.Database.BeginTransaction();
                    context.Users.AddRange(newUsers);
                    context.SaveChanges();
                    transaction.Commit();
                    logger.LogInformation($"[СИНХРОНИЗАЦИЯ] Успешно перенесено {newUsers.Count} новых пользователей из SQLite в MySQL!");
                }
                else
                {
                    logger.LogInformation("[СИНХРОНИЗАЦИЯ] Все пользователи из SQLite уже есть в MySQL.");
                }
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError($"Ошибка при инициализации/миграции БД: {ex.Message}");
    }
}

// 4. Запуск пайплайна
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithPreferredScheme("Bearer");
});

app.Run();

static bool IsPortOpen(string host, int port)
{
    try
    {
        using var client = new TcpClient();
        var result = client.BeginConnect(host, port, null, null);
        bool success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(400));
        return success && client.Connected;
    }
    catch
    {
        return false;
    }
}
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using CourseManagement.Data;
using CourseManagement.Middleware;
using CourseManagement.Repositories;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();
    });

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var adminEmail = builder.Configuration["AdminSeed:Email"];
    var adminPassword = builder.Configuration["AdminSeed:Password"];

    if (string.IsNullOrWhiteSpace(adminEmail) != string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException(
            "Both AdminSeed:Email and AdminSeed:Password must be configured together.");
    }

    var jwtKey = JwtOptionsHelper.ResolveSigningKey(builder.Configuration, builder.Environment);
    var jwtIssuer = JwtOptionsHelper.ResolveIssuer(builder.Configuration);
    var jwtAudience = JwtOptionsHelper.ResolveAudience(builder.Configuration);

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role
        };
    });

    builder.Services.AddAuthorization();
    builder.Services.AddMemoryCache();

    // Rate limiting (fixed window for Auth endpoints + global sliding window)
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddFixedWindowLimiter("auth", limiter =>
        {
            limiter.PermitLimit = 20;
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            limiter.QueueLimit = 0;
        });
    });

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new()
        {
            Title = "CourseManagement LMS API",
            Version = "v1",
            Description = "RESTful API cho hệ thống Quản lý Khóa học Trực tuyến (LMS)"
        });

        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Nhập AccessToken JWT (không cần tiền tố 'Bearer '):"
        });

        options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
        {
            { new OpenApiSecuritySchemeReference("Bearer", doc), new List<string>() }
        });
    });

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(connectionString));

    var allowedOriginsRaw = builder.Configuration["Cors:AllowedOrigins"]
        ?? "http://localhost:5173,http://localhost:3000,http://localhost:5023";
    var allowedOrigins = allowedOriginsRaw
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
        {
            if (allowedOrigins.Contains("*"))
            {
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            }
            else
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            }
        });
    });

    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(e => e.Value?.Errors.Count > 0)
                    .SelectMany(e => e.Value!.Errors.Select(x =>
                        string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Dữ liệu không đúng định dạng." : x.ErrorMessage))
                    .ToList();

                var response = new CourseManagement.DTOs.Common.ErrorResponse
                {
                    StatusCode = StatusCodes.Status400BadRequest,
                    Message = "Dữ liệu gửi lên không hợp lệ.",
                    Detail = string.Join("; ", errors),
                    TraceId = context.HttpContext.TraceIdentifier,
                    Timestamp = DateTime.UtcNow
                };

                return new BadRequestObjectResult(response);
            };
        });
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IFileRepository, FileRepository>();
    builder.Services.AddScoped<IFileService, FileService>();
    builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
    builder.Services.AddScoped<ILessonQuestionGeneratorService, LessonQuestionGeneratorService>();
    builder.Services.AddScoped<IAuditService, AuditService>();
    builder.Services.AddScoped<INotificationService, NotificationService>();
    builder.Services.AddScoped<IPaymentService, SandboxPaymentService>();
    builder.Services.AddScoped<ICertificateService, CertificateService>();

    var app = builder.Build();

    app.UseExceptionHandling();
    app.UseRequestLogging();

    // Auto-migrate & seed database cleanly on startup when relational DB is configured
    using (var scope = app.Services.CreateScope())
    {
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            if (ctx.Database.IsRelational())
            {
                await ctx.Database.MigrateAsync();
            }
            else
            {
                await ctx.Database.EnsureCreatedAsync();
            }

            await DbSeeder.SeedAsync(ctx, app.Configuration, app.Environment.IsDevelopment());
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Không thể kết nối/migrate database khi khởi động.");
        }
    }

    if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("EnableSwagger"))
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("Frontend");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.MapGet("/health", () => Results.Ok(new { status = "healthy", utc = DateTime.UtcNow }));
    if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("EnableSwagger"))
    {
        app.MapGet("/", () => Results.Redirect("/swagger"));
    }
    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Ứng dụng dừng bất thường khi khởi động.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;

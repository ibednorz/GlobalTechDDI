using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using GlobalTechDDI.Api.Auth;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT Auth
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretDevKey_ChangeInProduction_32chars!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "GlobalTechDDI",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "GlobalTechDDI",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IpamService>();
builder.Services.AddScoped<DnsService>();
builder.Services.AddScoped<DhcpService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<DnsExportService>();
builder.Services.AddScoped<RadiusExportService>();
builder.Services.AddSingleton<ExportFileService>();

// Export task handlers (D2: scheduling integration)
builder.Services.AddSingleton<IExportTaskHandler, DhcpExportTaskHandler>();
builder.Services.AddSingleton<IExportTaskHandler, DnsExportTaskHandler>();
builder.Services.AddSingleton<IExportTaskHandler, RadiusExportTaskHandler>();
builder.Services.AddSingleton<ExportSchedulerService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ExportSchedulerService>());

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddControllers(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "GlobalTech DDI API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "JWT token",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        BearerFormat = "JWT",
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Auto-create database on startup (with retry for Docker)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    for (var i = 0; i < 30; i++)
    {
        try
        {
            db.Database.EnsureCreated();
            logger.LogInformation("Database ready");
            break;
        }
        catch (Exception ex)
        {
            logger.LogWarning("DB not ready (attempt {Attempt}): {Message}", i + 1, ex.Message);
            Thread.Sleep(2000);
        }
    }

    // Seed demo data from embedded seed.sql if database is empty
    if (!db.Customers.Any())
    {
        logger.LogInformation("Database empty — loading seed data...");
        try
        {
            var assembly = typeof(Program).Assembly;
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("seed.sql"));
            if (resourceName != null)
            {
                using var stream = assembly.GetManifestResourceStream(resourceName)!;
                using var reader = new StreamReader(stream);
                var sql = reader.ReadToEnd();

                // Execute via raw ADO.NET connection for reliability with large scripts
                var conn = db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                    conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.CommandTimeout = 120;
                cmd.ExecuteNonQuery();
                logger.LogInformation("Seed data loaded successfully");
            }
            else
            {
                logger.LogWarning("seed.sql embedded resource not found");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load seed data: {Message}", ex.Message);
        }
    }

    // Seed admin user if none exists
    if (!db.Users.Any())
    {
        var adminUser = new GlobalTechDDI.Api.Models.AppUser
        {
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
            DisplayName = "Administrator",
            Email = "admin@globaltech.local"
        };
        db.Users.Add(adminUser);
        db.SaveChanges();
        logger.LogInformation("Admin user seeded (admin / admin123)");

        // Assign Admin role to admin user for all non-deleted nodes
        var adminRole = db.Roles.FirstOrDefault(r => r.Name == "Admin");
        var allNodes = db.Nodes.IgnoreQueryFilters().Where(n => !n.Deleted).ToList();
        if (adminRole != null && allNodes.Any())
        {
            foreach (var node in allNodes)
            {
                db.UserNodeRoles.Add(new GlobalTechDDI.Api.Models.UserNodeRole
                {
                    UserId = adminUser.Id,
                    NodeId = node.Id,
                    RoleId = adminRole.Id,
                    Editor = "system"
                });
            }
            db.SaveChanges();
            logger.LogInformation("Admin user assigned Admin role on {Count} nodes", allNodes.Count);
        }
    }

    // Ensure DHCP servers are linked to an export config (needed for DhcpExportTaskHandler)
    var unlinkedServers = db.DhcpServers.Where(s => !s.Deleted && s.ExportId == null).ToList();
    if (unlinkedServers.Any())
    {
        var defaultExport = db.DhcpExports.FirstOrDefault(e => !e.Deleted);
        if (defaultExport != null)
        {
            foreach (var s in unlinkedServers)
                s.ExportId = defaultExport.Id;
            db.SaveChanges();
            logger.LogInformation("Linked {Count} DHCP servers to export config '{Name}'", unlinkedServers.Count, defaultExport.Name);
        }
    }

    // Ensure default export scheduled tasks exist
    var defaultTasks = new (string Name, string Type, string Cron, string Config)[]
    {
        ("DHCP Export - All Servers", "DhcpExport", "0 */6 * * *", "{\"outputPath\":\"/export/dhcp\"}"),
        ("DNS CSV Export", "DnsExport", "0 2 * * *", "{\"outputPath\":\"/export/dns\"}"),
        ("RADIUS Export", "RadiusExport", "0 3 * * *", "{\"outputPath\":\"/export/radius\"}"),
    };
    foreach (var (name, type, cron, config) in defaultTasks)
    {
        if (!db.ScheduledTasks.Any(t => t.TaskType == type))
        {
            db.ScheduledTasks.Add(new GlobalTechDDI.Api.Models.ScheduledTask
            {
                Name = name,
                TaskType = type,
                CronExpression = cron,
                Enabled = true,
                Status = "Idle",
                Config = config,
                CreatedBy = "system"
            });
            logger.LogInformation("Created default scheduled task: {Name} ({Type})", name, type);
        }
    }
    db.SaveChanges();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

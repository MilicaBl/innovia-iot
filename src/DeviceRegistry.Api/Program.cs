using Microsoft.EntityFrameworkCore;
using Innovia.Shared.Models;

// Skapar en ny webapplikation med standardinställningar (läser t.ex. appsettings.json)
var builder = WebApplication.CreateBuilder(args);

// Registrerar databaskontexten InnoviaDbContext i DI-containern (Dependency Injection)
// UseNpgsql = använder PostgreSQL som databas
// ConnectionString("Db") = hämtar anslutningssträngen från appsettings.json
builder.Services.AddDbContext<InnoviaDbContext>(o => 
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));

// Lägger till tjänster för API-dokumentation
builder.Services.AddEndpointsApiExplorer();// Beskriver endpoints för Swagger
builder.Services.AddSwaggerGen();// Genererar Swagger UI (grafisk dokumentation)

builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowReactApp", policy =>
        {
            policy.SetIsOriginAllowed(_ => true)
             .AllowAnyHeader()
             .AllowAnyMethod()
             .AllowCredentials(); 
        
        });
});


//bygger appen
var app = builder.Build();
app.UseCors("AllowReactApp");

// Ensure database and tables exist (quick-start dev convenience)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InnoviaDbContext>();
    db.Database.EnsureCreated();
}

// Enable Swagger always (not only in Development)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "DeviceRegistry.Api v1");
    c.RoutePrefix = "swagger";
});

// Redirect root to Swagger UI for convenience
app.MapGet("/", () => Results.Redirect("/swagger"));

// ---- API ENDPOINTS ---- 

// POST /api/tenants
// Skapar en ny tenant (kund/organisation) i databasen
app.MapPost("/api/tenants", async (InnoviaDbContext db, Tenant t) => {
    db.Tenants.Add(t); // Lägger till tenant i databasen
    await db.SaveChangesAsync();// Sparar ändringen
    return Results.Created($"/api/tenants/{t.Id}", t);// Returnerar 201 Created med objektet
});

// POST /api/tenants/{tenantId}/devices
// Lägger till en ny enhet (device) kopplad till en viss tenant
app.MapPost("/api/tenants/{tenantId:guid}/devices", async (Guid tenantId, InnoviaDbContext db, Device d) => {
    d.TenantId = tenantId;// Kopplar device till rätt tenant
    db.Devices.Add(d); await db.SaveChangesAsync();
    return Results.Created($"/api/tenants/{tenantId}/devices/{d.Id}", d);
});

// GET /api/tenants/{tenantId}/devices/{deviceId}
// Hämtar en specifik device inom en tenant
app.MapGet("/api/tenants/{tenantId:guid}/devices/{deviceId:guid}", async (Guid tenantId, Guid deviceId, InnoviaDbContext db) => {
    var d = await db.Devices.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == deviceId);
    return d is null ? Results.NotFound() : Results.Ok(d);
});

// GET /api/tenants/{tenantId}/devices
// Hämtar alla devices för en specifik tenant
app.MapGet("/api/tenants/{tenantId:guid}/devices",
    async (Guid tenantId, InnoviaDbContext db) =>
{
    var list = await db.Devices
        .Where(d => d.TenantId == tenantId)
        .ToListAsync();
    return Results.Ok(list);
});

// Lookup tenant by slug (for cross-service resolution)
// GET /api/tenants/by-slug/{slug}
// Hämtar en tenant baserat på dess slug (t.ex. ett kortnamn)
app.MapGet("/api/tenants/by-slug/{slug}",
    async (string slug, InnoviaDbContext db) =>
{
    var t = await db.Tenants.FirstOrDefaultAsync(x => x.Slug == slug);
    return t is null ? Results.NotFound() : Results.Ok(t);
});

// Lookup device by serial within a tenant (for cross-service resolution)
// GET /api/tenants/{tenantId}/devices/by-serial/{serial}
// Hämtar en device baserat på serienummer inom en specifik tenant
app.MapGet("/api/tenants/{tenantId:guid}/devices/by-serial/{serial}",
    async (Guid tenantId, string serial, InnoviaDbContext db) =>
{
    var d = await db.Devices.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Serial == serial);
    return d is null ? Results.NotFound() : Results.Ok(d);
});

// Startar webapplikationen
app.Run();


// ---- MODELLER & DB-KONTEXT ----

// Databaskontexten som hanterar anslutningen till databasen och tabellerna
public class InnoviaDbContext : DbContext
{
    public InnoviaDbContext(DbContextOptions<InnoviaDbContext> o) : base(o) { }
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Device> Devices => Set<Device>();
}

public class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
}
public class Device
{
    public Guid Id { get; set; } = Guid.NewGuid();// Primärnyckel (autogenererad)
    public Guid TenantId { get; set; }// Koppling till Tenant
    public Guid? RoomId { get; set; }// Frivillig koppling till rum
    public string Model { get; set; } = "";
    public string Serial { get; set; } = "";
    public string Status { get; set; } = "active"; }

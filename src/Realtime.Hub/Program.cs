using Microsoft.AspNetCore.SignalR;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient();
builder.Services.AddSignalR();

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(
                "http://127.0.0.1:5500",
                "http://localhost:5500",
                "http://localhost:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();
app.UseCors("Frontend");
app.MapHub<TelemetryHub>("/hub/telemetry").RequireCors("Frontend");
app.Run();

public class TelemetryHub : Hub

{
 
    //Varje klient som ansluter kan “gå med i en grupp”
    public async Task JoinTenant(string tenantSlug, string tenantId)
 {
    await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant:{tenantSlug}");
    await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant:{tenantId}");
}


    public async Task PublishMeasurement(RealtimeMeasurement m)

    {
        await Clients.Group($"tenant:{m.TenantSlug}")//meddelandet ska skickas till alla klienter i gruppen.
            .SendAsync("measurementReceived", m);     
    }
    public async Task PublishAlert(Alert alert)
    {
        await Clients.Group($"tenant:{alert.TenantId}")
            .SendAsync("alertRaised", alert);
    }

}

public record RealtimeMeasurement(
    string TenantSlug,
    System.Guid DeviceId,
    string Type,
    double Value,
    System.DateTimeOffset Time
);
public record Alert(
    Guid TenantId,
    Guid DeviceId,
    string Type,
    double Value,
    DateTimeOffset Time,
    Guid RuleId,
    string Severity,
    string Message
);
public record TenantDto(Guid Id, string Slug);
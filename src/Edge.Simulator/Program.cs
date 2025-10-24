using MQTTnet;
using MQTTnet.Client;
using System.Text.Json;
using System.Text;
using System.Net.Http.Json;

// Skapar en MQTT-fabrik (från MQTTnet-biblioteket)
// MqttFactory används för att skapa klienter, servrar och managers.
var factory = new MqttFactory();
// Skapar en MQTT-klient som kan ansluta till en MQTT-broker
var client = factory.CreateMqttClient();

// Bygger anslutningsinställningar för MQTT-klienten
var options = new MqttClientOptionsBuilder()
    .WithTcpServer("localhost", 1883)
    .Build();

Console.WriteLine("Edge.Simulator starting… connecting to MQTT at localhost:1883");
try
{
    // Försöker ansluta till MQTT-brokern med de angivna inställningarna
    await client.ConnectAsync(options);
    Console.WriteLine("✅ Connected to MQTT broker.");
}
catch (Exception ex)
{
    // Om anslutningen misslyckas visas ett felmeddelande i konsolen
    Console.WriteLine($"❌ Failed to connect to MQTT broker: {ex.Message}");
    throw;// kastar vidare felet så att programmet stoppas
}
using var http = new HttpClient();
var tenantId = "3fa85f64-5717-4562-b3fc-2c963f66afa6";
var devices = await http.GetFromJsonAsync<List<Device>>(
    $"http://localhost:5101/api/tenants/{tenantId}/devices"
);


// Skapar en slumpgenerator som används för att variera sensorvärden
var rand = new Random();

// Här simulerar programmet en enhet som kontinuerligt skickar mätdata var 10:e sekund
while (true)
{
    foreach (var device in devices)
    {
        //skapa metrics baserat pa modell
        object[] metrics = device.Model switch
        {
            var m when m.StartsWith("TempSensor") => new object[]
            {
                new { type = "temperature", value =21.5 + rand.NextDouble()*10 , unit = "C" }
            },
            var m when m.StartsWith("CO2Sensor") => new object[]
        {
                new { type = "co2", value = 400 + rand.Next(0, 800), unit = "ppm" }
        },
            var m when m.StartsWith("Motion") => new object[]
            {
                 new { type = "motion", value = rand.Next(0,2) == 1 ? 1.0 : 0.0 }
            },
            var m when m.StartsWith("PowerMeter") => new object[]
            {
                new { type = "power", value = 100 + rand.Next(0,400), unit = "W" }
            },
            var m when m.StartsWith("SecCam") => new object[]
            {
                new { type = "security", value = 1.0 }//1=ok 0=not ok 
            },
            _ => Array.Empty<object>()
        };
        // Bygger ett objekt som representerar sensordata
            var payload = new
        {
            deviceId = device.Serial,
            apiKey = device.Serial,
            timestamp = DateTimeOffset.UtcNow,
            metrics
        };

        // MQTT-topic som meddelandet publiceras till
        var topic = $"tenants/innovia/devices/{device.Id}/measurements";
        // Serialiserar objektet till JSON så att det kan skickas som text
        var json = JsonSerializer.Serialize(payload);

        // Bygger själva MQTT-meddelandet (topic + innehåll)
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(Encoding.UTF8.GetBytes(json))
            .Build();

        // Publicerar (skickar) meddelandet till MQTT-brokern
        await client.PublishAsync(message);

        Console.WriteLine($"[{DateTimeOffset.UtcNow:o}] Published to '{topic}': {json}");
    }
    // Väntar 10 sekunder innan nästa mätning skickas
    await Task.Delay(TimeSpan.FromSeconds(10));
}
public class Device
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? RoomId { get; set; }
    public string Model { get; set; } = "";
    public string Serial { get; set; } = "";
    public string Status { get; set; } = "active";
}

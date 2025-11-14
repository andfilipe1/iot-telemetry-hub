using Dapper;
using Npgsql;
using TelemetryHub.Domain.Devices;

var pgConn = args.Length > 0 ? args[0] : "Host=localhost;Port=5432;Database=telemetryhub;Username=postgres;Password=postgrespassword";

await using var conn = new NpgsqlConnection(pgConn);
await conn.OpenAsync();

const string schemaSql = @"
create table if not exists devices (
  id text primary key,
  name text not null,
  description text,
  location text,
  status smallint not null,
  metadata jsonb
);

create index if not exists idx_devices_status on devices(status);
create index if not exists idx_devices_name on devices(name);
";
await conn.ExecuteAsync(schemaSql);

var devices = new[]
{
    new { Id = "device-001", Name = "Sensor de Temperatura - Sala 1", Description = "Sensor de temperatura ambiente", Location = "Sala 1 - Andar 1", Status = (short)DeviceStatus.Active, Metadata = (Dictionary<string, object>?)null },
    new { Id = "device-002", Name = "Sensor de Vibração - Máquina A", Description = "Sensor de vibração industrial", Location = "Linha de Produção A", Status = (short)DeviceStatus.Active, Metadata = (Dictionary<string, object>?)null },
    new { Id = "device-003", Name = "Sensor de Umidade - Estufa", Description = "Sensor de umidade relativa", Location = "Estufa Principal", Status = (short)DeviceStatus.Active, Metadata = (Dictionary<string, object>?)new Dictionary<string, object> { ["type"] = "humidity", ["unit"] = "%" } },
    new { Id = "device-004", Name = "Sensor de Pressão - Tanque", Description = "Sensor de pressão de tanque", Location = "Tanque 1", Status = (short)DeviceStatus.InMaintenance, Metadata = (Dictionary<string, object>?)null },
    new { Id = "device-005", Name = "Sensor de Temperatura - Sala 2", Description = "Sensor de temperatura ambiente", Location = "Sala 2 - Andar 2", Status = (short)DeviceStatus.Active, Metadata = (Dictionary<string, object>?)null }
};

const string insertSql = @"
insert into devices (id, name, description, location, status, metadata)
values (@Id, @Name, @Description, @Location, @Status, @Metadata::jsonb)
on conflict (id) do update set
  name = excluded.name,
  description = excluded.description,
  location = excluded.location,
  status = excluded.status,
  metadata = excluded.metadata
";

foreach (var device in devices)
{
    await conn.ExecuteAsync(insertSql, device);
    Console.WriteLine($"✓ Device seeded: {device.Id} - {device.Name}");
}

Console.WriteLine($"\n✅ Seeded {devices.Length} devices successfully!");
Console.WriteLine($"   Database: {pgConn.Split(';').FirstOrDefault(s => s.StartsWith("Database="))?.Split('=')[1] ?? "telemetryhub"}");

using System.Data.Common;
using System.Text.Json.Serialization;
using EnergyReport.Api.Blob;
using EnergyReport.Api.Data;
using EnergyReport.Api.Services;
using EnergyReport.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));
}

builder.Services.AddControllers()
    .AddJsonOptions(o => { o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); });
builder.Services.AddOpenApi();

var reportDbConnectionString = builder.Configuration.GetConnectionString("ReportDb")
                               ??
                               "Host=localhost;Port=5432;Database=energyreport;Username=energyreport;Password=energyreport";
var auditDbConnectionString = builder.Configuration.GetConnectionString("ReportAuditDb")
                              ?? reportDbConnectionString;

builder.Services.AddScoped<DbConnection>(_ => new NpgsqlConnection(reportDbConnectionString));

builder.Services.AddDbContext<ReportDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));

builder.Services.AddDbContext<OutboxDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));

builder.Services.AddDbContext<ReportAuditDbContext>(options =>
    options.UseNpgsql(auditDbConnectionString));

builder.Services.AddSingleton(KafkaSettings.Producer(builder.Configuration));
builder.Services.AddSingleton<IKafkaTransport, KafkaTransport>();

builder.Services.AddEnergyReportMessaging();

builder.Services.Configure<ReportBlobOptions>(builder.Configuration.GetSection("ReportBlob"));
builder.Services.AddSingleton<IReportFileReader, LocalReportFileReader>();

builder.Services.AddScoped<IEnergyReportService, EnergyReportService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

if (corsOrigins.Length > 0)
{
    app.UseCors("Frontend");
}

app.UseAuthorization();

app.MapControllers();

app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", () => Results.Ok());

app.Run();

public partial class Program;
using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator;
using EnergyReport.Orchestrator.Data;
using EnergyReport.Orchestrator.Handlers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("OrchestratorDb")
    ?? "Host=localhost;Port=5432;Database=energyreport;Username=energyreport;Password=energyreport";

builder.Services.AddScoped<DbConnection>(_ => new NpgsqlConnection(connectionString));

builder.Services.AddDbContext<OrchestratorDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));
builder.Services.AddDbContext<OutboxDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));

builder.Services.AddSingleton(KafkaSettings.Producer(builder.Configuration));
builder.Services.AddSingleton<IKafkaTransport, KafkaTransport>();
builder.Services.AddEnergyReportMessaging();

builder.Services.AddSingleton(KafkaSettings.Consumer(builder.Configuration, "energyreport-orchestrator"));

builder.Services.AddScoped<IReportEventHandler, ReportRequestedHandler>();
builder.Services.AddScoped<IReportEventHandler, ReportGeneratedHandler>();
builder.Services.AddScoped<IReportEventHandler, ReportSentHandler>();
builder.Services.AddScoped<IReportEventHandler, ReportCancellationRequestedHandler>();
builder.Services.AddScoped<IReportEventHandler, ReportGenerationFailedHandler>();
builder.Services.AddEnergyReportConsumer<EnergyReportEventDispatcher>();

var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", () => Results.Ok());

app.Run();

internal partial class Program;

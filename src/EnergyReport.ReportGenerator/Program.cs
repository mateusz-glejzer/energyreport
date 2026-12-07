using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using EnergyReport.Messaging;
using EnergyReport.ReportGenerator;
using EnergyReport.ReportGenerator.Blob;
using EnergyReport.ReportGenerator.Data;
using EnergyReport.ReportGenerator.Generation;
using EnergyReport.ReportGenerator.Metering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ReportGeneratorDb")
    ?? "Host=localhost;Port=5432;Database=energyreport;Username=energyreport;Password=energyreport";

builder.Services.AddScoped<DbConnection>(_ => new NpgsqlConnection(connectionString));

builder.Services.AddDbContext<ReportGeneratorDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));
builder.Services.AddDbContext<OutboxDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<DbConnection>()));

builder.Services.AddSingleton(KafkaSettings.Producer(builder.Configuration));
builder.Services.AddSingleton<IKafkaTransport, KafkaTransport>();
builder.Services.AddEnergyReportMessaging();

builder.Services.AddSingleton(KafkaSettings.Consumer(builder.Configuration, "energyreport-reportgenerator"));

builder.Services.Configure<ReportBlobOptions>(builder.Configuration.GetSection("ReportBlob"));
builder.Services.Configure<ReportGenerationOptions>(builder.Configuration.GetSection("ReportGeneration"));
builder.Services.AddSingleton<IReportBlobStore, LocalReportBlobStore>();
builder.Services.AddSingleton<IMeteringDataProvider, MockMeteringDataProvider>();
builder.Services.AddSingleton<IReportFileBuilder, ExcelReportBuilder>();
builder.Services.AddSingleton<IReportFileBuilder, CsvReportBuilder>();
builder.Services.AddSingleton<IReportFileBuilderResolver, ReportFileBuilderResolver>();

builder.Services.AddEnergyReportConsumer<ReportGenerationDispatcher>();

var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", () => Results.Ok());

app.Run();

internal partial class Program;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using EnergyReport.EmailService;
using EnergyReport.EmailService.Email;
using EnergyReport.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("EmailServiceDb")
    ?? "Host=localhost;Port=5432;Database=energyreport;Username=energyreport;Password=energyreport";

builder.Services.AddDbContext<OutboxDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddDbContext<EnergyReport.EmailService.Data.ReportDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton(KafkaSettings.Producer(builder.Configuration));
builder.Services.AddSingleton<IKafkaTransport, KafkaTransport>();
builder.Services.AddEnergyReportMessaging();

builder.Services.AddSingleton(KafkaSettings.Consumer(builder.Configuration, "energyreport-emailservice"));

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();

builder.Services.AddEnergyReportConsumer<EmailDispatcher>();

var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", () => Results.Ok());

app.Run();

internal partial class Program;

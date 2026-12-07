namespace EnergyReport.EmailService.Email;

public class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string FromAddress { get; set; } = "noreply@energyreport.local";
    public string FromDisplayName { get; set; } = "EnergyReport";
}

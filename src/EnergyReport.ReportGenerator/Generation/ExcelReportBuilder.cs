using ClosedXML.Excel;
using EnergyReport.Contracts;

namespace EnergyReport.ReportGenerator.Generation;

public class ExcelReportBuilder : IReportFileBuilder
{
    private const int HeaderRow = 4;

    public ReportFormat Format => ReportFormat.EXCEL;
    public string FileExtension => ".xlsx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public byte[] Build(ReportContent content)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Report");

        sheet.Cell(1, 1).Value = "ReportId";
        sheet.Cell(1, 2).Value = content.ReportId.ToString();
        sheet.Cell(2, 1).Value = "Period";
        sheet.Cell(2, 2).Value = $"{content.DateFrom:O}..{content.DateTo:O}";
        sheet.Cell(3, 1).Value = "Format";
        sheet.Cell(3, 2).Value = content.Format.ToString();

        string[] columns = ["MeteringPoint", "TotalConsumptionKwh", "PeakDemandKw", "ReadingCount"];
        for (var i = 0; i < columns.Length; i++)
            sheet.Cell(HeaderRow, i + 1).Value = columns[i];
        sheet.Row(HeaderRow).Style.Font.Bold = true;

        var row = HeaderRow + 1;
        foreach (var r in content.Rows)
        {
            sheet.Cell(row, 1).Value = r.MeteringPoint;
            sheet.Cell(row, 2).Value = r.TotalConsumptionKwh;
            sheet.Cell(row, 3).Value = r.PeakDemandKw;
            sheet.Cell(row, 4).Value = r.ReadingCount;
            row++;
        }

        sheet.Column(1).Width = 40;
        sheet.Columns(2, 4).Width = 22;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}

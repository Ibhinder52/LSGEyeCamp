using ClosedXML.Excel;
using LSGEyeCamp.Models;

namespace LSGEyeCamp.Services;

public static class GlaucomaExcelExporter
{
    private const string Green = "#006a38";

    public static byte[] Build(IReadOnlyList<GlaucomaEntry> entries, DateTime reportDate)
    {
        using var workbook = new XLWorkbook();
        BuildSummary(workbook.Worksheets.Add("Summary"), entries, reportDate);
        BuildData(workbook.Worksheets.Add("Glaucoma Test"), entries, reportDate);
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildData(IXLWorksheet ws, IReadOnlyList<GlaucomaEntry> entries, DateTime reportDate)
    {
        ws.Cell(1, 1).Value = $"Glaucoma Test Report - {reportDate:dd MMM yyyy}   (Total: {entries.Count})";
        ws.Range(1, 1, 1, 10).Merge().Style.Font.SetBold().Font.SetFontSize(14);

        string[] headers =
        {
            "S.No", "ITS No", "Gender", "Age", "Right Eye IOP (mmHg)", "Right Eye Status",
            "Left Eye IOP (mmHg)", "Left Eye Status", "Overall Result", "Tested At"
        };
        const int headerRow = 3;
        for (int c = 0; c < headers.Length; c++) ws.Cell(headerRow, c + 1).Value = headers[c];
        Header(ws.Range(headerRow, 1, headerRow, headers.Length));

        int row = headerRow + 1, n = 1;
        foreach (var e in entries.OrderBy(x => x.Id))
        {
            ws.Cell(row, 1).Value = n++;
            ws.Cell(row, 2).SetValue(e.ITSNo);
            ws.Cell(row, 3).Value = e.Gender ?? "";
            if (e.Age.HasValue) ws.Cell(row, 4).Value = e.Age.Value;
            if (e.RightEyeIop.HasValue) ws.Cell(row, 5).Value = e.RightEyeIop.Value;
            Colour(ws.Cell(row, 6), e.RightEyeStatus);
            if (e.LeftEyeIop.HasValue) ws.Cell(row, 7).Value = e.LeftEyeIop.Value;
            Colour(ws.Cell(row, 8), e.LeftEyeStatus);
            var overall = GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus);
            Colour(ws.Cell(row, 9), overall);
            ws.Cell(row, 10).Value = e.CreatedDate.ToString("dd-MMM-yyyy hh:mm tt");
            row++;
        }

        if (entries.Count > 0)
            ws.Range(headerRow, 1, row - 1, headers.Length).Style.Border
                .SetInsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorder(XLBorderStyleValues.Thin);

        ws.SheetView.FreezeRows(headerRow);
        ws.Columns().AdjustToContents(headerRow, row, 10, 40);
    }

    private static void BuildSummary(IXLWorksheet ws, IReadOnlyList<GlaucomaEntry> entries, DateTime reportDate)
    {
        int total = entries.Count;
        int row = 1;
        ws.Cell(row, 1).Value = "Glaucoma Test - Summary Report";
        ws.Range(row, 1, row, 4).Merge().Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.FromHtml(Green));
        row++;
        ws.Cell(row, 1).Value = $"Date: {reportDate:dd MMM yyyy}    Generated: {reportDate:hh:mm tt}";
        ws.Cell(row, 1).Style.Font.SetFontColor(XLColor.Gray);
        row += 2;

        var overall = entries.Select(e => GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus)).ToList();
        int low = overall.Count(o => o == GlaucomaClassifier.Low);
        int normal = overall.Count(o => o == GlaucomaClassifier.Normal);
        int high = overall.Count(o => o == GlaucomaClassifier.HighRisk);
        int uniqueIts = entries.Select(e => e.ITSNo).Distinct().Count();

        row = Table(ws, row, "Overview", new (string, int)[]
        {
            ("Total tests", total),
            ("Unique ITS numbers", uniqueIts),
            ("Repeat tests (same ITS)", total - uniqueIts),
        }, total, false);

        row = Table(ws, row, "Result per Person (worst eye)", new (string, int)[]
        {
            ("Lower (below 10)", low),
            ("Normal (10 - 24)", normal),
            ("Higher - High Risk (above 24)", high),
        }, total, true);

        // Right / Left side by side
        string[] cats = { GlaucomaClassifier.Low, GlaucomaClassifier.Normal, GlaucomaClassifier.HighRisk };
        ws.Cell(row, 1).Value = "Per Eye";
        ws.Cell(row, 2).Value = "Right Eye";
        ws.Cell(row, 3).Value = "Left Eye";
        Header(ws.Range(row, 1, row, 3));
        ws.Range(row, 2, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        row++;
        foreach (var cat in cats)
        {
            ws.Cell(row, 1).Value = cat == GlaucomaClassifier.Low ? "Lower (below 10)"
                : cat == GlaucomaClassifier.Normal ? "Normal (10 - 24)" : "Higher - High Risk (above 24)";
            ws.Cell(row, 2).Value = entries.Count(e => e.RightEyeStatus == cat);
            ws.Cell(row, 3).Value = entries.Count(e => e.LeftEyeStatus == cat);
            Colour(ws.Cell(row, 1), cat);
            row++;
        }
        ws.Cell(row, 1).Value = "Not tested";
        ws.Cell(row, 2).Value = entries.Count(e => e.RightEyeIop is null);
        ws.Cell(row, 3).Value = entries.Count(e => e.LeftEyeIop is null);
        row++;

        var r = entries.Where(e => e.RightEyeIop.HasValue).Select(e => e.RightEyeIop!.Value).ToList();
        var l = entries.Where(e => e.LeftEyeIop.HasValue).Select(e => e.LeftEyeIop!.Value).ToList();
        ws.Cell(row, 1).Value = "Average IOP (mmHg)";
        if (r.Count > 0) ws.Cell(row, 2).Value = Math.Round(r.Average(), 1);
        if (l.Count > 0) ws.Cell(row, 3).Value = Math.Round(l.Average(), 1);
        row++;
        ws.Cell(row, 1).Value = "Highest IOP (mmHg)";
        if (r.Count > 0) ws.Cell(row, 2).Value = r.Max();
        if (l.Count > 0) ws.Cell(row, 3).Value = l.Max();
        row++;
        ws.Cell(row, 1).Value = "Lowest IOP (mmHg)";
        if (r.Count > 0) ws.Cell(row, 2).Value = r.Min();
        if (l.Count > 0) ws.Cell(row, 3).Value = l.Min();
        row += 2;

        // Both / one eye affected
        int bothHigh = entries.Count(e => e.RightEyeStatus == GlaucomaClassifier.HighRisk && e.LeftEyeStatus == GlaucomaClassifier.HighRisk);
        int rightOnly = entries.Count(e => e.RightEyeStatus == GlaucomaClassifier.HighRisk && e.LeftEyeStatus != GlaucomaClassifier.HighRisk);
        int leftOnly = entries.Count(e => e.LeftEyeStatus == GlaucomaClassifier.HighRisk && e.RightEyeStatus != GlaucomaClassifier.HighRisk);
        row = Table(ws, row, "High Risk Detail", new (string, int)[]
        {
            ("Both eyes high", bothHigh),
            ("Right eye only", rightOnly),
            ("Left eye only", leftOnly),
        }, high, true);

        // Demographics
        string G(GlaucomaEntry e) => string.IsNullOrWhiteSpace(e.Gender) ? "Not recorded" : e.Gender!;
        var highList = entries.Where(e => GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus) == GlaucomaClassifier.HighRisk).ToList();
        row = Table(ws, row, "By Gender",
            entries.GroupBy(G).OrderByDescending(g => g.Count()).Select(g => (g.Key, g.Count())).ToList(), total, true);
        row = Table(ws, row, "By Age Group", AgeGroups(entries), total, true);
        row = Table(ws, row, "Result by Gender (Lower / Normal / Higher)",
            entries.GroupBy(G).OrderBy(g => g.Key).SelectMany(g => new (string, int)[]
            {
                ($"{g.Key} - Lower", g.Count(e => GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus) == GlaucomaClassifier.Low)),
                ($"{g.Key} - Normal", g.Count(e => GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus) == GlaucomaClassifier.Normal)),
                ($"{g.Key} - Higher", g.Count(e => GlaucomaClassifier.Overall(e.RightEyeStatus, e.LeftEyeStatus) == GlaucomaClassifier.HighRisk)),
            }).ToList(), total, true);
        row = Table(ws, row, "High Risk by Gender",
            highList.GroupBy(G).OrderByDescending(g => g.Count()).Select(g => (g.Key, g.Count())).ToList(), highList.Count, true);
        row = Table(ws, row, "High Risk by Age Group", AgeGroups(highList), highList.Count, true);
        var ages = entries.Where(e => e.Age.HasValue).Select(e => e.Age!.Value).ToList();
        if (ages.Count > 0)
            row = Table(ws, row, "Age Statistics", new (string, int)[]
            {
                ("Youngest", ages.Min()), ("Oldest", ages.Max()), ("Average", (int)Math.Round(ages.Average())),
            }, total, false);

        // IOP ranges
        var all = r.Concat(l).ToList();
        row = Table(ws, row, "IOP Distribution (all readings)", new (string, int)[]
        {
            ("Below 10", all.Count(v => v < 10)),
            ("10 - 14", all.Count(v => v >= 10 && v <= 14)),
            ("15 - 19", all.Count(v => v > 14 && v <= 19)),
            ("20 - 24", all.Count(v => v > 19 && v <= 24)),
            ("25 - 30", all.Count(v => v > 24 && v <= 30)),
            ("Above 30", all.Count(v => v > 30)),
        }, all.Count, true);

        // By hour
        var byHour = entries.GroupBy(e => e.CreatedDate.Hour).OrderBy(g => g.Key)
            .Select(g => ($"{DateTime.Today.AddHours(g.Key):hh tt} - {DateTime.Today.AddHours(g.Key + 1):hh tt}", g.Count())).ToList();
        Table(ws, row, "Tests by Hour", byHour, total, true);

        ws.Column(1).Width = 36;
        for (int c = 2; c <= 4; c++) ws.Column(c).Width = 16;
        ws.ShowGridLines = false;
    }

    private static List<(string, int)> AgeGroups(IEnumerable<GlaucomaEntry> items)
    {
        var list = items.ToList();
        var buckets = new (string Label, int Min, int Max)[]
        {
            ("0 - 12", 0, 12), ("13 - 17", 13, 17), ("18 - 30", 18, 30), ("31 - 40", 31, 40),
            ("41 - 50", 41, 50), ("51 - 60", 51, 60), ("61 - 70", 61, 70), ("Above 70", 71, 200),
        };
        return buckets.Select(b => (b.Label, list.Count(e => e.Age >= b.Min && e.Age <= b.Max))).ToList();
    }

    private static int Table(IXLWorksheet ws, int row, string title, IEnumerable<(string Label, int Count)> items, int total, bool showPercent)
    {
        ws.Cell(row, 1).Value = title;
        ws.Cell(row, 2).Value = "Count";
        if (showPercent) ws.Cell(row, 3).Value = "% of Total";
        Header(ws.Range(row, 1, row, showPercent ? 3 : 2));
        ws.Range(row, 2, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        row++;
        foreach (var (label, count) in items)
        {
            ws.Cell(row, 1).Value = label;
            ws.Cell(row, 2).Value = count;
            if (showPercent)
            {
                ws.Cell(row, 3).Value = total > 0 ? (double)count / total : 0;
                ws.Cell(row, 3).Style.NumberFormat.Format = "0.0%";
            }
            ws.Range(row, 1, row, showPercent ? 3 : 2).Style.Border.SetBottomBorder(XLBorderStyleValues.Hair);
            row++;
        }
        return row + 1;
    }

    private static void Header(IXLRange range)
    {
        range.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        range.Style.Fill.SetBackgroundColor(XLColor.FromHtml(Green));
        range.Style.Alignment.WrapText = true;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private static void Colour(IXLCell cell, string? status)
    {
        if (string.IsNullOrEmpty(status)) return;
        cell.Value = status;
        var (bg, fg) = status switch
        {
            GlaucomaClassifier.Low => ("#fff4d6", "#8a5a00"),
            GlaucomaClassifier.Normal => ("#dff5e7", "#006a38"),
            _ => ("#fde2e2", "#b42318")
        };
        cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml(bg));
        cell.Style.Font.SetFontColor(XLColor.FromHtml(fg)).Font.SetBold();
    }
}

using ClosedXML.Excel;
using LSGEyeCamp.Models;

namespace LSGEyeCamp.Services;

public static class EyeCampExcelExporter
{
    public static byte[] Build(IReadOnlyList<EyeCampEntry> entries, DateTime reportDate)
    {
        using var workbook = new XLWorkbook();
        BuildSummarySheet(workbook.Worksheets.Add("Summary"), entries, reportDate);
        var ws = workbook.Worksheets.Add("Eye Camp Screening");

        string[] headers =
        {
            "S.No", "ITS No", "Gender", "Age", "Wearing Glasses", "Cataract Detected", "First Time Detection",
            "Distance Vision (L)", "Distance Vision (R)", "Near Vision (L)", "Near Vision (R)",
            "Color Blindness (L)", "Color Blindness (R)",
            "Rx R SPH", "Rx R CYL", "Rx R AXIS", "Rx R ADD", "Rx R VA",
            "Rx L SPH", "Rx L CYL", "Rx L AXIS", "Rx L ADD", "Rx L VA",
            "Right Eye IOP (mmHg)", "Right Eye Glaucoma Status",
            "Left Eye IOP (mmHg)", "Left Eye Glaucoma Status",
            "Remarks", "Screened At"
        };

        ws.Cell(1, 1).Value = $"Eye Camp Screening Report - {reportDate:dd MMM yyyy}   (Total: {entries.Count})";
        ws.Range(1, 1, 1, headers.Length).Merge().Style
            .Font.SetBold().Font.SetFontSize(14);

        const int headerRow = 3;
        for (int c = 0; c < headers.Length; c++)
            ws.Cell(headerRow, c + 1).Value = headers[c];

        var headerRange = ws.Range(headerRow, 1, headerRow, headers.Length);
        headerRange.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        headerRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#006a38"));
        headerRange.Style.Alignment.WrapText = true;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        int row = headerRow + 1;
        int n = 1;
        foreach (var e in entries.OrderBy(x => x.Id))
        {
            int c = 1;
            ws.Cell(row, c++).Value = n++;
            ws.Cell(row, c++).SetValue(e.ITSNo);
            ws.Cell(row, c++).Value = e.Gender;
            ws.Cell(row, c++).Value = e.Age;
            ws.Cell(row, c++).Value = e.CurrentlyWearingGlasses ? "Yes" : "No";
            ws.Cell(row, c++).Value = e.CataractsDetected ? "Yes" : "No";
            ws.Cell(row, c++).Value = e.FirstTimeDetection ? "Yes" : "No";
            ws.Cell(row, c++).Value = e.DistanceVisionLeft ?? "";
            ws.Cell(row, c++).Value = e.DistanceVisionRight ?? "";
            ws.Cell(row, c++).Value = e.NearVisionLeft ?? "";
            ws.Cell(row, c++).Value = e.NearVisionRight ?? "";
            ws.Cell(row, c++).Value = e.ColorBlindnessLeft ?? "";
            ws.Cell(row, c++).Value = e.ColorBlindnessRight ?? "";
            ws.Cell(row, c++).SetValue(e.RightEyeSph ?? "");
            ws.Cell(row, c++).SetValue(e.RightEyeCyl ?? "");
            ws.Cell(row, c++).SetValue(e.RightEyeAxis ?? "");
            ws.Cell(row, c++).SetValue(e.RightEyeAdd ?? "");
            ws.Cell(row, c++).SetValue(e.RightEyeVa ?? "");
            ws.Cell(row, c++).SetValue(e.LeftEyeSph ?? "");
            ws.Cell(row, c++).SetValue(e.LeftEyeCyl ?? "");
            ws.Cell(row, c++).SetValue(e.LeftEyeAxis ?? "");
            ws.Cell(row, c++).SetValue(e.LeftEyeAdd ?? "");
            ws.Cell(row, c++).SetValue(e.LeftEyeVa ?? "");

            if (e.RightEyeIop.HasValue) ws.Cell(row, c).Value = e.RightEyeIop.Value;
            c++;
            var rs = ws.Cell(row, c++);
            rs.Value = e.RightEyeGlaucomaStatus ?? "";
            Colour(rs, e.RightEyeGlaucomaStatus);

            if (e.LeftEyeIop.HasValue) ws.Cell(row, c).Value = e.LeftEyeIop.Value;
            c++;
            var ls = ws.Cell(row, c++);
            ls.Value = e.LeftEyeGlaucomaStatus ?? "";
            Colour(ls, e.LeftEyeGlaucomaStatus);

            ws.Cell(row, c++).Value = e.Remarks ?? "";
            ws.Cell(row, c++).Value = e.CreatedDate.ToString("dd-MMM-yyyy hh:mm tt");
            row++;
        }

        if (entries.Count > 0)
        {
            ws.Range(headerRow, 1, row - 1, headers.Length).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
        }

        ws.SheetView.FreezeRows(headerRow);
        ws.Columns().AdjustToContents(headerRow, row, 8, 45);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    // ---------- Summary sheet ----------

    private static void BuildSummarySheet(IXLWorksheet ws, IReadOnlyList<EyeCampEntry> entries, DateTime reportDate)
    {
        int total = entries.Count;
        int row = 1;

        ws.Cell(row, 1).Value = "Eye Camp Screening - Summary Report";
        ws.Range(row, 1, row, 4).Merge().Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.FromHtml("#006a38"));
        row++;
        ws.Cell(row, 1).Value = $"Date: {reportDate:dd MMM yyyy}    Generated: {reportDate:hh:mm tt}";
        ws.Cell(row, 1).Style.Font.SetFontColor(XLColor.Gray);
        row += 2;

        // Overview
        row = Table(ws, row, "Overview", new[]
        {
            ("Total screenings", total),
            ("Wearing glasses", entries.Count(e => e.CurrentlyWearingGlasses)),
            ("Cataract detected", entries.Count(e => e.CataractsDetected)),
            ("First time detection", entries.Count(e => e.FirstTimeDetection)),
            ("Unique ITS numbers", entries.Select(e => e.ITSNo).Distinct().Count()),
            ("Repeat ITS entries (duplicates)", total - entries.Select(e => e.ITSNo).Distinct().Count()),
        }, total, showPercent: false);

        // Gender
        row = Table(ws, row, "By Gender", Group(entries, e => e.Gender), total);

        // Age groups
        row = Table(ws, row, "By Age Group", AgeGroups(entries), total);
        var ages = entries.Select(e => e.Age).Where(a => a > 0).ToList();
        if (ages.Count > 0)
        {
            row = Table(ws, row, "Age Statistics", new[]
            {
                ("Youngest", ages.Min()),
                ("Oldest", ages.Max()),
                ("Average", (int)Math.Round(ages.Average())),
            }, total, showPercent: false);
        }

        // Gender x Glasses / Cataract
        row = Table(ws, row, "Glasses by Gender", Group(entries.Where(e => e.CurrentlyWearingGlasses), e => e.Gender), entries.Count(e => e.CurrentlyWearingGlasses));
        row = Table(ws, row, "Cataract by Gender", Group(entries.Where(e => e.CataractsDetected), e => e.Gender), entries.Count(e => e.CataractsDetected));
        row = Table(ws, row, "Glasses by Age Group", AgeGroups(entries.Where(e => e.CurrentlyWearingGlasses)), entries.Count(e => e.CurrentlyWearingGlasses));
        row = Table(ws, row, "Cataract by Age Group", AgeGroups(entries.Where(e => e.CataractsDetected)), entries.Count(e => e.CataractsDetected));

        // Glaucoma
        row = GlaucomaTable(ws, row, entries);

        // Vision tests (Right / Left)
        row = EyeTable(ws, row, "Distance Vision", entries, e => e.DistanceVisionRight, e => e.DistanceVisionLeft);
        row = EyeTable(ws, row, "Near Vision", entries, e => e.NearVisionRight, e => e.NearVisionLeft);
        row = EyeTable(ws, row, "Color Blindness", entries, e => e.ColorBlindnessRight, e => e.ColorBlindnessLeft);

        // Prescription
        int rxAny = entries.Count(e => HasRx(e));
        row = Table(ws, row, "Spectacle Prescription", new[]
        {
            ("Prescription given (any value)", rxAny),
            ("No prescription", total - rxAny),
        }, total);

        // Screenings by hour
        var byHour = entries
            .GroupBy(e => e.CreatedDate.Hour)
            .OrderBy(g => g.Key)
            .Select(g => ($"{DateTime.Today.AddHours(g.Key):hh tt} - {DateTime.Today.AddHours(g.Key + 1):hh tt}", g.Count()))
            .ToList();
        row = Table(ws, row, "Screenings by Hour", byHour, total);

        ws.Column(1).Width = 38;
        ws.Column(2).Width = 16;
        ws.Column(3).Width = 16;
        ws.Column(4).Width = 16;
        ws.Column(5).Width = 16;
        ws.ShowGridLines = false;
    }

    private static bool HasRx(EyeCampEntry e) =>
        new[] { e.RightEyeSph, e.RightEyeCyl, e.RightEyeAxis, e.RightEyeAdd, e.LeftEyeSph, e.LeftEyeCyl, e.LeftEyeAxis, e.LeftEyeAdd }
            .Any(v => !string.IsNullOrWhiteSpace(v));

    private static List<(string, int)> Group(IEnumerable<EyeCampEntry> items, Func<EyeCampEntry, string> key) =>
        items.GroupBy(e => string.IsNullOrWhiteSpace(key(e)) ? "Not recorded" : key(e).Trim())
             .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
             .Select(g => (g.Key, g.Count())).ToList();

    private static List<(string, int)> AgeGroups(IEnumerable<EyeCampEntry> items)
    {
        var list = items.ToList();
        var buckets = new (string Label, int Min, int Max)[]
        {
            ("0 - 12", 0, 12), ("13 - 17", 13, 17), ("18 - 30", 18, 30), ("31 - 40", 31, 40),
            ("41 - 50", 41, 50), ("51 - 60", 51, 60), ("61 - 70", 61, 70), ("Above 70", 71, 200),
        };
        return buckets.Select(b => (b.Label, list.Count(e => e.Age >= b.Min && e.Age <= b.Max))).ToList();
    }

    private static int Table(IXLWorksheet ws, int row, string title, IEnumerable<(string Label, int Count)> items, int total, bool showPercent = true)
    {
        ws.Cell(row, 1).Value = title;
        var titleRange = ws.Range(row, 1, row, showPercent ? 3 : 2);
        titleRange.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        titleRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#006a38"));
        ws.Cell(row, 2).Value = "Count";
        if (showPercent) ws.Cell(row, 3).Value = "% of Total";
        ws.Range(row, 2, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        row++;

        int start = row;
        foreach (var (label, count) in items)
        {
            ws.Cell(row, 1).Value = label;
            ws.Cell(row, 2).Value = count;
            if (showPercent)
            {
                ws.Cell(row, 3).Value = total > 0 ? (double)count / total : 0;
                ws.Cell(row, 3).Style.NumberFormat.Format = "0.0%";
            }
            row++;
        }
        if (row > start)
            ws.Range(start, 1, row - 1, showPercent ? 3 : 2).Style.Border.SetBottomBorder(XLBorderStyleValues.Hair);
        return row + 1;
    }

    // Right / Left side-by-side table for a vision-style field
    private static int EyeTable(IXLWorksheet ws, int row, string title, IReadOnlyList<EyeCampEntry> entries,
        Func<EyeCampEntry, string?> right, Func<EyeCampEntry, string?> left)
    {
        string Norm(string? v) => string.IsNullOrWhiteSpace(v) ? "Not recorded" : v.Trim();
        var rg = entries.GroupBy(e => Norm(right(e))).ToDictionary(g => g.Key, g => g.Count());
        var lg = entries.GroupBy(e => Norm(left(e))).ToDictionary(g => g.Key, g => g.Count());
        var keys = rg.Keys.Union(lg.Keys)
            .OrderBy(k => k == "Not recorded" ? 1 : 0).ThenBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

        ws.Cell(row, 1).Value = title;
        ws.Cell(row, 2).Value = "Right Eye";
        ws.Cell(row, 3).Value = "Left Eye";
        var head = ws.Range(row, 1, row, 3);
        head.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        head.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#006a38"));
        ws.Range(row, 2, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        row++;

        foreach (var k in keys)
        {
            ws.Cell(row, 1).Value = k;
            ws.Cell(row, 2).Value = rg.GetValueOrDefault(k);
            ws.Cell(row, 3).Value = lg.GetValueOrDefault(k);
            ws.Range(row, 1, row, 3).Style.Border.SetBottomBorder(XLBorderStyleValues.Hair);
            row++;
        }
        return row + 1;
    }

    private static int GlaucomaTable(IXLWorksheet ws, int row, IReadOnlyList<EyeCampEntry> entries)
    {
        string[] cats = { GlaucomaClassifier.Low, GlaucomaClassifier.Normal, GlaucomaClassifier.HighRisk };

        ws.Cell(row, 1).Value = "Glaucoma Screening (IOP)";
        ws.Cell(row, 2).Value = "Right Eye";
        ws.Cell(row, 3).Value = "Left Eye";
        var head = ws.Range(row, 1, row, 3);
        head.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        head.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#006a38"));
        ws.Range(row, 2, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        row++;

        foreach (var cat in cats)
        {
            var label = cat == GlaucomaClassifier.Low ? "Lower (below 10)"
                      : cat == GlaucomaClassifier.Normal ? "Normal (10 - 24)"
                      : "Higher - High Risk (above 24)";
            ws.Cell(row, 1).Value = label;
            ws.Cell(row, 2).Value = entries.Count(e => e.RightEyeGlaucomaStatus == cat);
            ws.Cell(row, 3).Value = entries.Count(e => e.LeftEyeGlaucomaStatus == cat);
            Colour(ws.Cell(row, 1), cat);
            ws.Range(row, 1, row, 3).Style.Border.SetBottomBorder(XLBorderStyleValues.Hair);
            row++;
        }
        ws.Cell(row, 1).Value = "IOP not recorded";
        ws.Cell(row, 2).Value = entries.Count(e => string.IsNullOrEmpty(e.RightEyeGlaucomaStatus));
        ws.Cell(row, 3).Value = entries.Count(e => string.IsNullOrEmpty(e.LeftEyeGlaucomaStatus));
        row++;

        var rIop = entries.Where(e => e.RightEyeIop.HasValue).Select(e => e.RightEyeIop!.Value).ToList();
        var lIop = entries.Where(e => e.LeftEyeIop.HasValue).Select(e => e.LeftEyeIop!.Value).ToList();
        ws.Cell(row, 1).Value = "Average IOP (mmHg)";
        if (rIop.Count > 0) { ws.Cell(row, 2).Value = Math.Round(rIop.Average(), 1); }
        if (lIop.Count > 0) { ws.Cell(row, 3).Value = Math.Round(lIop.Average(), 1); }
        row++;
        ws.Cell(row, 1).Value = "Highest IOP (mmHg)";
        if (rIop.Count > 0) ws.Cell(row, 2).Value = rIop.Max();
        if (lIop.Count > 0) ws.Cell(row, 3).Value = lIop.Max();
        row += 2;

        // Per person (worst eye wins)
        string Cat(EyeCampEntry e)
        {
            var s = new[] { e.RightEyeGlaucomaStatus, e.LeftEyeGlaucomaStatus };
            if (s.Contains(GlaucomaClassifier.HighRisk)) return GlaucomaClassifier.HighRisk;
            if (s.Contains(GlaucomaClassifier.Low)) return GlaucomaClassifier.Low;
            if (s.Contains(GlaucomaClassifier.Normal)) return GlaucomaClassifier.Normal;
            return "IOP not recorded";
        }
        var byPerson = entries.GroupBy(Cat).ToDictionary(g => g.Key, g => g.Count());
        var items = new List<(string, int)>
        {
            ("Lower", byPerson.GetValueOrDefault(GlaucomaClassifier.Low)),
            ("Normal", byPerson.GetValueOrDefault(GlaucomaClassifier.Normal)),
            ("Higher (High Risk)", byPerson.GetValueOrDefault(GlaucomaClassifier.HighRisk)),
            ("IOP not recorded", byPerson.GetValueOrDefault("IOP not recorded")),
        };
        row = Table(ws, row, "Glaucoma per Person (worst eye)", items, entries.Count);

        // Glaucoma high-risk by gender
        var high = entries.Where(e => Cat(e) == GlaucomaClassifier.HighRisk).ToList();
        row = Table(ws, row, "High Risk Glaucoma by Gender", Group(high, e => e.Gender), high.Count);
        row = Table(ws, row, "High Risk Glaucoma by Age Group", AgeGroups(high), high.Count);
        return row;
    }

    private static void Colour(IXLCell cell, string? status)
    {
        if (string.IsNullOrEmpty(status)) return;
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

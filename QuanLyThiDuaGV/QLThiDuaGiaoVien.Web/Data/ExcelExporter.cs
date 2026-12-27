using System.Data;
using ClosedXML.Excel;

namespace QLThiDuaGiaoVien.Web.Data;

public record ExcelSheetData(string SheetName, string Title, DataTable Table);

public static class ExcelExporter
{
    public static byte[] BuildWorkbook(params ExcelSheetData[] sheets)
    {
        using var wb = new XLWorkbook();
        foreach (var sheet in sheets)
        {
            string safeName = SanitizeSheetName(sheet.SheetName);
            var ws = wb.Worksheets.Add(safeName);
            var dt = sheet.Table;
            int colCount = Math.Max(1, dt.Columns.Count);

            // Title row
            ws.Range(1, 1, 1, colCount).Merge();
            var titleCell = ws.Cell(1, 1);
            titleCell.Value = sheet.Title;
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 14;
            titleCell.Style.Font.FontColor = XLColor.White;
            titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0E7490");
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(1).Height = 28;

            // Export timestamp subtitle
            ws.Range(2, 1, 2, colCount).Merge();
            var subCell = ws.Cell(2, 1);
            subCell.Value = $"Ngày xuất báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm} | Tổng số dòng: {dt.Rows.Count}";
            subCell.Style.Font.Italic = true;
            subCell.Style.Font.FontSize = 10;
            subCell.Style.Font.FontColor = XLColor.FromHtml("#334155");
            subCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");
            subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Row(2).Height = 19;

            // Header row
            const int headerRow = 4;
            for (int c = 0; c < dt.Columns.Count; c++)
            {
                var cell = ws.Cell(headerRow, c + 1);
                cell.Value = dt.Columns[c].ColumnName;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#155E75");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.WrapText = true;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
            ws.Row(headerRow).Height = 26;

            // Data rows
            for (int r = 0; r < dt.Rows.Count; r++)
            {
                int excelRow = headerRow + 1 + r;
                bool isEven = r % 2 == 1;
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    var cell = ws.Cell(excelRow, c + 1);
                    object val = dt.Rows[r][c];
                    if (val == DBNull.Value || val == null)
                    {
                        cell.Value = "";
                    }
                    else if (val is DateTime d)
                    {
                        cell.Value = d;
                        cell.Style.DateFormat.Format = "dd/MM/yyyy";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    else if (val is decimal dec)
                    {
                        cell.Value = dec;
                        cell.Style.NumberFormat.Format = dt.Columns[c].ColumnName.Contains("Điểm") ? "0.00" : "#,##0";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else if (val is double dbl)
                    {
                        cell.Value = dbl;
                        cell.Style.NumberFormat.Format = "0.00";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else if (val is int iVal)
                    {
                        cell.Value = iVal;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    else
                    {
                        cell.Value = val.ToString() ?? "";
                        cell.Style.Alignment.WrapText = true;
                    }

                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    if (isEven)
                    {
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F9FF");
                    }
                }
            }

            if (dt.Rows.Count > 0)
            {
                ws.Range(headerRow, 1, headerRow + dt.Rows.Count, dt.Columns.Count).SetAutoFilter();
            }
            ws.Columns(1, colCount).AdjustToContents(minWidth: 10, maxWidth: 42);
            ws.SheetView.FreezeRows(headerRow);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string SanitizeSheetName(string name)
    {
        char[] invalid = ['\\', '/', '?', '*', '[', ']', ':'];
        string cleaned = new(name.Where(ch => !invalid.Contains(ch)).ToArray());
        cleaned = string.IsNullOrWhiteSpace(cleaned) ? "BaoCao" : cleaned.Trim();
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }
}

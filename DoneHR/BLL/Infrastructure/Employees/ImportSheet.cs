using System.Globalization;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;

namespace BLL.Infrastructure.Employees
{
    public sealed record SheetRow(int RowNumber, List<string> Cells);

    public sealed record SheetContent(List<string> Headers, List<SheetRow> Rows);

    /// <summary>
    /// The first worksheet of an .xlsx file: the headers of row 1 up to its last filled cell, and every later
    /// row with a value under them, as text. A date cell becomes yyyy-MM-dd and a number is written without
    /// the file's formatting, so the checks read one form whatever the sheet's locale.
    /// </summary>
    public static class ImportSheet
    {
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>InvalidDataException or FileFormatException when the file is not a workbook with a sheet.</summary>
        public static SheetContent Read(Stream stream)
        {
            RefuseNonWorkbook(stream);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First();
            var columnCount = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            var headers = Enumerable.Range(1, columnCount).Select(column => Text(sheet.Cell(1, column))).ToList();

            var rows = new List<SheetRow>();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            for (var row = 2; row <= lastRow; row++)
            {
                var cells = Enumerable.Range(1, columnCount).Select(column => Text(sheet.Cell(row, column))).ToList();
                if (cells.Any(cell => cell.Length > 0))
                    rows.Add(new SheetRow(row, cells));
            }
            return new SheetContent(headers, rows);
        }

        /// <summary>ClosedXML fails without a clear exception on a package that holds no workbook, so the package is opened first.</summary>
        private static void RefuseNonWorkbook(Stream stream)
        {
            using (var document = SpreadsheetDocument.Open(stream, isEditable: false))
            {
                if (document.WorkbookPart?.Workbook?.Sheets?.HasChildren != true)
                    throw new InvalidDataException("The file holds no worksheet.");
            }
            stream.Position = 0;
        }

        private static string Text(IXLCell cell) => cell.DataType switch
        {
            XLDataType.Blank => string.Empty,
            XLDataType.DateTime => cell.GetDateTime().ToString(DateFormat, CultureInfo.InvariantCulture),
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            XLDataType.Text => cell.GetText().Trim(),
            _ => cell.GetFormattedString().Trim(),
        };
    }
}

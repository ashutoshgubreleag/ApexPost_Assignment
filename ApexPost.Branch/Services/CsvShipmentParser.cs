using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The file as a whole cannot be imported. The message is for the user.</summary>
public sealed class CsvFileException(string message) : Exception(message);

/// <summary>
/// Reads a customer's CSV into rows. The first line names the columns, in any order. Values may be quoted, with "" for a quote.
/// The checks repeat the API's rules so the preview can show problems before anything is sent; the API still has the last word.
/// </summary>
public static partial class CsvShipmentParser
{
    private static readonly string[] Columns = ["TrackingNumber", "RecipientName", "RecipientPhone", "Address", "City", "WeightKg"];

    public static List<CsvRow> Parse(string text, int maxRows)
    {
        var records = Split(text);
        if (records.Count == 0) throw new CsvFileException("The file is empty.");

        var header = records[0].Fields.Select(f => f.Trim()).ToList();
        var index = Columns.Select(c => header.FindIndex(h => h.Equals(c, StringComparison.OrdinalIgnoreCase))).ToArray();
        var missing = Columns.Where((_, i) => index[i] < 0).ToList();
        if (missing.Count > 0) throw new CsvFileException($"The first line must name the columns. Missing: {string.Join(", ", missing)}.");
        if (records.Count == 1) throw new CsvFileException("The file has column names but no rows.");
        if (records.Count - 1 > maxRows) throw new CsvFileException($"The file has {records.Count - 1} rows; the limit is {maxRows}. Nothing was read.");

        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<CsvRow>();
        foreach (var (line, fields) in records.Skip(1))
        {
            string Field(int column) => index[column] < fields.Count ? fields[index[column]].Trim() : string.Empty;

            var weightOk = decimal.TryParse(Field(5), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var weight);
            var shipment = new Shipment
            {
                TrackingNumber = Field(0),
                RecipientName = Field(1),
                RecipientPhone = Field(2),
                Address = Field(3),
                City = Field(4),
                WeightKg = weight,
            };

            var problems = new List<string>();
            if (!TrackingPattern().IsMatch(shipment.TrackingNumber)) problems.Add("Tracking number must look like APX-12345678.");
            else if (!seen.TryAdd(shipment.TrackingNumber, line)) problems.Add($"Same tracking number as line {seen[shipment.TrackingNumber]}.");
            Required(problems, "Recipient name", shipment.RecipientName, 200);
            if (!PhonePattern().IsMatch(shipment.RecipientPhone)) problems.Add("Phone number is not in a valid format.");
            Required(problems, "Address", shipment.Address, 200);
            Required(problems, "City", shipment.City, 100);
            if (!weightOk) problems.Add("Weight is not a number (use a point for decimals).");
            else if (weight is < 0.1m or > 70m) problems.Add("Weight must be between 0.1 and 70 kg.");

            rows.Add(new CsvRow
            {
                LineNumber = line,
                Shipment = shipment,
                State = problems.Count == 0 ? CsvRowState.Ready : CsvRowState.Invalid,
                Detail = string.Join(" ", problems),
            });
        }

        return rows;
    }

    private static void Required(List<string> problems, string name, string value, int max)
    {
        if (value.Length == 0) problems.Add($"{name} is missing.");
        else if (value.Length > max) problems.Add($"{name} is longer than {max} characters.");
    }

    /// <summary>Splits into records, each with the line it starts on. A quoted value may hold commas and line breaks. Blank lines are skipped.</summary>
    private static List<(int Line, List<string> Fields)> Split(string text)
    {
        var records = new List<(int, List<string>)>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var line = 1;
        var start = 1;

        void EndRecord()
        {
            fields.Add(field.ToString());
            field.Clear();
            if (fields.Any(f => !string.IsNullOrWhiteSpace(f))) records.Add((start, fields));
            fields = [];
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\n') line++;
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') field.Append(text[++i]);
                else quoted = false;
            }
            else if (c == '"' && field.Length == 0) quoted = true;
            else if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n')
            {
                EndRecord();
                start = line;
            }
            else if (c != '\r') field.Append(c);
        }

        if (quoted) throw new CsvFileException($"A quoted value starting on line {start} is never closed.");
        EndRecord();
        return records;
    }

    [GeneratedRegex(@"^APX-\d{8}$")] private static partial Regex TrackingPattern();
    [GeneratedRegex(@"^\+?[0-9][0-9 ()\-]{6,18}[0-9]$")] private static partial Regex PhonePattern();
}

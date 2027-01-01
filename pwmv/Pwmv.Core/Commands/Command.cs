using System.Globalization;
using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

internal sealed record Command(string Name, string? Session = null, long? IfRevision = null,
    OpenRequest? Model = null, int IdleTimeout = 900, string? Output = null,
    string? Section = null, string? Filter = null, JsonObject? Changes = null,
    int Step = 1, ImageSize? Size = null, string? Axis = null, string[]? Samples = null, int? Columns = null);

internal sealed record Reply(int ExitCode, JsonNode Data)
{
    internal static Reply Error(Failure failure, string command, string? session = null,
        long? revision = null, long? expected = null)
    {
        JsonObject data = new() { ["command"] = command, ["code"] = failure.Code, ["error"] = failure.Message };
        if (session != null) data["session"] = session;
        if (revision != null) data["revision"] = revision;
        if (expected != null) data["expected"] = expected;
        if (failure.Field != null) data["field"] = failure.Field;
        if (failure.Reason != null) data["reason"] = failure.Reason;
        if (failure.Stage != null) data["stage"] = failure.Stage;
        if (failure.Path != null) data["path"] = failure.Path;
        if (failure.Min != null) data["min"] = failure.Min;
        if (failure.Max != null) data["max"] = failure.Max;
        return new(failure.ExitCode, data);
    }
}

internal static class Check
{
    internal static readonly Failure Cancelled = new("cancelled", "Request cancelled.", 130);

    internal static ViewerException Invalid(string field, string? message = null, double? min = null, double? max = null)
        => new(new("invalid_argument", message ?? $"Invalid or missing value for {field}.", 2, field, Min: min, Max: max));

    internal static int Integer(string value, string field, int min = int.MinValue) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n) && n >= min
            ? n : throw Invalid(field, $"Expected an integer in {min}..{int.MaxValue} for {field}.", min, int.MaxValue);

    internal static double Number(string value, string field) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n)
            ? n : throw Invalid(field, $"Expected a finite number for {field}.");

    internal static string[] List(string value, string field)
    {
        var items = value.Split(',', StringSplitOptions.TrimEntries);
        if (items.Any(string.IsNullOrEmpty)) throw Invalid(field);
        return items;
    }

    internal static void Require(string field, Availability status)
    {
        if (status.Available) return;
        var code = status.Reason == "missing_dependency" ? "missing_dependency" : "unsupported_feature";
        throw new ViewerException(new(code, $"{field} is unavailable ({status.Reason}).",
            Field: field, Reason: status.Reason, Path: status.Path));
    }
}

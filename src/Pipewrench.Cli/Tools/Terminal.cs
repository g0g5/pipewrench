using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pipewrench.Tools;

internal static class Terminal
{
    private sealed class Screen : IDisposable
    {
        public Screen() => Console.Write("\e[?1049h\e[?25l");
        public void Dispose() => Console.Write("\e[0m\e[?25h\e[?1049l");
        public static void Draw(string title, IEnumerable<string> lines, string hint)
        {
            var frame = new StringBuilder("\e[H\e[1;36m  ").Append(title).Append("\e[0m\e[K\r\n\e[K\r\n");
            foreach (var line in lines.Take(Math.Max(1, Console.WindowHeight - 4)))
            {
                string safe = string.Concat(line.Select(c => char.IsControl(c) ? ' ' : c));
                if (line.StartsWith('>')) frame.Append("\e[7m");
                frame.Append(safe.AsSpan(0, Math.Min(safe.Length, Math.Max(1, Console.WindowWidth - 1))));
                frame.Append("\e[0m\e[K\r\n");
            }
            Console.Write(frame.Append("\e[J\r\n\e[36m  ").Append(hint).Append("\e[0m"));
        }

        public static ConsoleKeyInfo Read()
        {
            var key = Console.ReadKey(true);
            return key.Key == ConsoleKey.Escape ? throw new OperationCanceledException() : key;
        }
    }

    public static string Choose(string label, string[] ids)
    {
        using var screen = new Screen();
        int at = 0;
        while (true)
        {
            var lines = ids.Select((id, i) => $"{(at == i ? '>' : ' ')}  {id}");
            Screen.Draw($"Choose {label}", lines.Skip(Math.Max(0, at - Console.WindowHeight + 5)),
                "↑↓ Navigate   Enter Select   Esc Cancel");
            switch (Screen.Read().Key)
            {
                case ConsoleKey.UpArrow: at = (at + ids.Length - 1) % ids.Length; break;
                case ConsoleKey.DownArrow: at = (at + 1) % ids.Length; break;
                case ConsoleKey.Enter: return ids[at];
            }
        }
    }

    public static Plan[] Select(Plan[] plans)
    {
        using var screen = new Screen();
        int at = 0, scroll = 0;
        var selected = plans.Select(p => p.Applicable).ToArray();
        while (true)
        {
            var plan = plans[at];
            int height = Math.Clamp(Console.WindowHeight / 2 - 2, 1, plans.Length);
            int start = Math.Clamp(at - height / 2, 0, plans.Length - height);
            var lines = new List<string>();
            for (int i = start; i < start + height; i++)
            {
                var item = plans[i];
                lines.Add($"{(at == i ? '>' : ' ')} [{(selected[i] ? 'x' : ' ')}] {item.Id,-14} {item.Status,-10} {item.Engine,-8} {item.Name}");
            }
            lines.Add("");
            lines.Add($"  {plan.Id} · {plan.ToolCount} built-in tools");
            var details = new List<string> { plan.InstallDir!, string.Join(", ", plan.Tools!) };
            if (plan.Reason != null) details.Insert(0, plan.Reason);
            if (plan.Defaults != null)
                foreach (var (id, defaults) in plan.Defaults)
                    details.Add($"{id}: {JsonSerializer.SerializeToNode(defaults, ToolJson.Cli.Tool)!.ToJsonString()}");
            details.AddRange(plan.Changes.Select(c => c.ToString()));
            int width = Math.Max(1, Console.WindowWidth - 5);
            var wrapped = details.SelectMany(s => s.Chunk(width).Select(chunk => "  " + new string(chunk))).ToList();
            scroll = Math.Clamp(scroll, 0, Math.Max(0, wrapped.Count - 1));
            lines.AddRange(wrapped.Skip(scroll));
            Screen.Draw($"Discover installed games   {at + 1}/{plans.Length}", lines,
                "↑↓ Move   Space Toggle   A All   PgUp/Dn Details   Enter Apply   Esc Cancel");
            switch (Screen.Read().Key)
            {
                case ConsoleKey.UpArrow: at = (at + plans.Length - 1) % plans.Length; scroll = 0; break;
                case ConsoleKey.DownArrow: at = (at + 1) % plans.Length; scroll = 0; break;
                case ConsoleKey.PageDown: scroll += 3; break;
                case ConsoleKey.PageUp: scroll -= 3; break;
                case ConsoleKey.Spacebar when plan.Applicable: selected[at] = !selected[at]; break;
                case ConsoleKey.A: selected = plans.Select(p => p.Applicable).ToArray(); break;
                case ConsoleKey.Enter: return plans.Where((_, i) => selected[i]).ToArray();
            }
        }
    }

    public static JsonObject ProfileForm(ref string? id, Profile? current)
    {
        string[] fields = ["id", "name", "engine", "installDir"];
        string[] values = [id ?? "", current?.Name() ?? "", current?.Engine() ?? "source", current?.Directory() ?? ""];
        var result = Edit(current == null ? "Create profile" : "Edit profile", fields, values, current != null,
            () => current?.Template == null && Path.IsPathFullyQualified(values[3])
                ? "Detected in bin: " + string.Join(", ", Discovery.Probe(values[1], values[2], values[3]).Builtins.Keys)
                : "Engine: source / goldsrc");
        id = values[0];
        return result;
    }

    public static JsonObject ToolForm(ref string? id, Tool? current, string? path)
    {
        string[] fields = ["id", "name", "path", "workingDir", "mode", "args", "env"];
        string[] values = [id ?? "", current?.Name ?? "", current?.Path ?? path ?? "", current?.WorkingDir ?? "",
            current?.Mode ?? (current == null ? "auto" : "wait"),
            JsonSerializer.Serialize(current?.Args ?? [], ToolJson.Default.StringArray),
            JsonSerializer.Serialize(current?.Env ?? [], ToolJson.Default.DictionaryStringString)];
        var result = Edit(current == null ? "Add tool" : "Edit tool", fields, values, current != null,
            () => "args: JSON string array    env: JSON object    mode: wait / detach");
        id = values[0];
        // Do not turn unchanged template variables into permanent overrides.
        if (result["env"] is JsonObject env && current?.Env != null)
            foreach (var (key, value) in current.Env)
                if (env[key]?.GetValue<string>() == value) env.Remove(key);
        return result;
    }

    private static JsonObject Edit(string title, string[] fields, string[] values, bool editing, Func<string> preview)
    {
        using var screen = new Screen();
        string[] original = [.. values];
        int first = editing ? 1 : 0;
        int at = first, cursor = values[first].Length;
        string? error = null;
        while (true)
        {
            string value = values[at];
            string[] choices = fields[at] switch
            {
                "engine" => ["source", "goldsrc"],
                "mode" => editing ? ["wait", "detach"] : ["auto", "wait", "detach"],
                _ => []
            };
            var lines = fields.Select((key, i) =>
            {
                string text = values[i];
                if (i == at)
                {
                    if (choices.Length != 0) text = "◀ " + text + " ▶";
                    else text = text.Insert(cursor, "│")[Math.Max(0, cursor - Math.Max(1, Console.WindowWidth - 24))..];
                }
                return $"{(i == at ? '>' : ' ')}  {key,-15} {text}";
            });
            Screen.Draw(title, [.. lines, "", "   " + (error ?? preview())],
                "Tab Next   ↑↓ Field   ←→ Choose / move   Enter Save   Esc Cancel");
            var key = Screen.Read();
            error = null;
            if (key.Key == ConsoleKey.Enter)
            {
                try
                {
                    Input.Id(values[0]);
                    var result = new JsonObject();
                    for (int i = 1; i < fields.Length; i++)
                    {
                        if (editing && original[i] == values[i]) continue;
                        if (!editing && (values[i] == "" || fields[i] == "mode" && values[i] == "auto")) continue;
                        result[fields[i]] = fields[i] is "args" or "env"
                            ? JsonNode.Parse(values[i]) ?? throw new JsonException($"Invalid {fields[i]}") : values[i];
                    }
                    if (fields.Contains("engine")) result.Deserialize(ToolJson.Cli.Settings)!.Validate(editing);
                    else result.Deserialize(ToolJson.Cli.Tool)!.Validate(editing);
                    return result;
                }
                catch (Exception ex) when (ex is InvalidDataException or JsonException) { error = ex.Message; }
            }
            else if (key.Key is ConsoleKey.Tab or ConsoleKey.UpArrow or ConsoleKey.DownArrow)
            {
                bool back = key.Key == ConsoleKey.UpArrow || key.Modifiers.HasFlag(ConsoleModifiers.Shift);
                at += back ? -1 : 1;
                if (at < first) at = values.Length - 1;
                if (at >= values.Length) at = first;
                cursor = values[at].Length;
            }
            else if (choices.Length > 0)
            {
                if (key.Key is ConsoleKey.LeftArrow or ConsoleKey.RightArrow or ConsoleKey.Spacebar)
                    values[at] = choices[(Array.IndexOf(choices, value) + choices.Length + (key.Key == ConsoleKey.LeftArrow ? -1 : 1)) % choices.Length];
            }
            else switch (key.Key)
            {
                case ConsoleKey.LeftArrow when cursor > 0: cursor--; break;
                case ConsoleKey.RightArrow when cursor < value.Length: cursor++; break;
                case ConsoleKey.Home: cursor = 0; break;
                case ConsoleKey.End: cursor = value.Length; break;
                case ConsoleKey.Backspace when cursor > 0: values[at] = value.Remove(--cursor, 1); break;
                case ConsoleKey.Delete when cursor < value.Length: values[at] = value.Remove(cursor, 1); break;
                default:
                    if (!char.IsControl(key.KeyChar)) values[at] = value.Insert(cursor++, key.KeyChar.ToString());
                    break;
            }
        }
    }
}

using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Plugin.VariableFont.BuildTasks;

public class ValidateVariableFontsTask : Task
{
    [Required]
    public ITaskItem[] MauiFonts { get; set; }

    [Required]
    public ITaskItem[] XamlFiles { get; set; }

    // vf:VariableFont.FontFamily wins over the control's own FontFamily, as at runtime.
    private static readonly Regex VfFontFamilyRegex = new(@"\w+:VariableFont\.FontFamily\s*=\s*""([^""]+)""");
    private static readonly Regex FontFamilyRegex = new(@"(?<![\w.:])FontFamily\s*=\s*""([^""]+)""");
    private static readonly Regex VfPropertyRegex = new(@"\w+:VariableFont\.(\w+)\s*=");

    public override bool Execute()
    {
        // Every name a font can be referenced by → its axes.
        // e.g. "OpenSans-Regular" → [], "OpenSans" (alias) → []
        var fontAxes = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var font in MauiFonts)
        {
            var path = font.ItemSpec;

            if (!File.Exists(path)) continue;

            List<string> axes;
            try
            {
                axes = FontVariableAxisReader.GetAxes(path);
            }
            catch (Exception e)
            {
                // A font the reader cannot parse must never break the consumer's build.
                Log.LogMessage(MessageImportance.Low, $"[VF] Could not read axes from '{path}': {e.Message}");
                continue;
            }

            fontAxes[Path.GetFileNameWithoutExtension(path)] = axes;

            var alias = font.GetMetadata("Alias");
            if (!string.IsNullOrWhiteSpace(alias))
                fontAxes[alias] = axes;

            var link = font.GetMetadata("Link");
            if (!string.IsNullOrWhiteSpace(link))
                fontAxes[Path.GetFileNameWithoutExtension(link)] = axes;

            Log.LogMessage(MessageImportance.Low, $"[VF] Registered font: '{Path.GetFileName(path)}' alias='{alias}' axes={axes.Count}");
        }

        foreach (var xaml in XamlFiles)
        {
            if (!File.Exists(xaml.ItemSpec)) continue;

            var text = File.ReadAllText(xaml.ItemSpec);

            // Validate each element (start tag) that uses vf:VariableFont.* — the FontFamily must come from
            // the same element, never from a neighbouring one.
            foreach (var (start, tag) in ElementsWithVariableFont(text))
            {
                var line = LineOf(text, start);
                var fontName = VfFontFamilyRegex.Match(tag) is { Success: true } vf ? vf.Groups[1].Value
                    : FontFamilyRegex.Match(tag) is { Success: true } ff ? ff.Groups[1].Value
                    : null;

                // No FontFamily on the element (inherited from a Style or set in code), or a markup
                // extension ({Binding}, {StaticResource}…): nothing can be checked at build time.
                if (fontName is null || fontName.StartsWith("{", StringComparison.Ordinal))
                {
                    Log.LogMessage(MessageImportance.Low, $"[VF] {xaml.ItemSpec}({line}): no literal FontFamily on the element. Skipping.");
                    continue;
                }

                if (!TryGetAxes(fontAxes, fontName, out var axes))
                {
                    Log.LogMessage(MessageImportance.Low, $"[VF] Font '{fontName}' not found in MauiFont list. Skipping (system font or dynamic).");
                    continue;
                }

                if (axes.Count == 0)
                {
                    Log.LogWarning(null, "VF002", null, xaml.ItemSpec, line, 0, line, 0,
                        $"Font '{fontName}' is not a variable font. VariableFont properties will be ignored.");
                    continue;
                }

                foreach (Match axis in VfPropertyRegex.Matches(tag))
                {
                    var prop = axis.Groups[1].Value;
                    var axisTag = prop switch
                    {
                        "ExtrusionDepth" => "EDPT",
                        "EdgeHighlight"  => "EHLT",
                        "Weight"         => "wght",
                        _                => null
                    };

                    if (axisTag != null && !axes.Contains(axisTag))
                    {
                        Log.LogWarning(null, "VF004", null, xaml.ItemSpec, line, 0, line, 0,
                            $"Font '{fontName}' does not support axis '{axisTag}' (VariableFont.{prop}). The property will be ignored.");
                    }
                }
            }
        }

        return !Log.HasLoggedErrors;
    }

    // Start tags (from '<' to the closing '>') that contain a vf:VariableFont.* attribute.
    private static IEnumerable<(int Start, string Tag)> ElementsWithVariableFont(string text)
    {
        var seen = new HashSet<int>();
        foreach (Match match in VfPropertyRegex.Matches(text))
        {
            var start = text.LastIndexOf('<', match.Index);
            if (start < 0 || !seen.Add(start)) continue;

            var end = IndexOfTagEnd(text, start);
            if (end < 0) continue;

            yield return (start, text.Substring(start, end - start + 1));
        }
    }

    // First '>' after start that is not inside a quoted attribute value.
    private static int IndexOfTagEnd(string text, int start)
    {
        char quote = '\0';
        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0') { if (c == quote) quote = '\0'; }
            else if (c == '"' || c == '\'') quote = c;
            else if (c == '>') return i;
        }
        return -1;
    }

    private static int LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index; i++)
            if (text[i] == '\n') line++;
        return line;
    }

    private static bool TryGetAxes(Dictionary<string, List<string>> fontAxes, string fontName, out List<string> axes)
    {
        if (fontAxes.TryGetValue(fontName, out axes)) return true;

        // Ignore hyphens, underscores and spaces ("Open Sans" ↔ "OpenSans-Regular" style aliases).
        static string Normalize(string s) => s.Replace("-", "").Replace("_", "").Replace(" ", "");
        var normalized = Normalize(fontName);
        var key = fontAxes.Keys.FirstOrDefault(k => Normalize(k).Equals(normalized, StringComparison.OrdinalIgnoreCase));
        if (key is null) return false;

        axes = fontAxes[key];
        return true;
    }
}

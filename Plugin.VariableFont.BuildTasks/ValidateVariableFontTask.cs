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

    public override bool Execute()
    {
        // Mapeia TODOS os nomes possíveis -> axes
        // Ex: "OpenSans-Regular" -> [], "OpenSans" -> [] (alias)
        var fontAxes = new Dictionary<string, List<string>>(System.StringComparer.OrdinalIgnoreCase);
        
        foreach (var font in MauiFonts)
        {
            var path = font.ItemSpec;
            
            if (!File.Exists(path)) continue;

            var axes = FontVariableAxisReader.GetAxes(path);

            // Nome do arquivo sem extensão (ex: "OpenSans-Regular")
            var fileName = Path.GetFileNameWithoutExtension(path);
            fontAxes[fileName] = axes;

            // Alias definido no csproj (ex: Alias="OpenSans")
            var alias = font.GetMetadata("Alias");
            if (!string.IsNullOrWhiteSpace(alias))
                fontAxes[alias] = axes;

            // Link metadata (outro jeito que o MAUI usa)
            var link = font.GetMetadata("Link");
            if (!string.IsNullOrWhiteSpace(link))
                fontAxes[Path.GetFileNameWithoutExtension(link)] = axes;

            Log.LogMessage(MessageImportance.Low, $"[VF] Registered font: '{fileName}' alias='{alias}' axes={axes.Count}");
        }
        
        var fontRegex = new Regex(@"FontFamily\s*=\s*""([^""]+)""");
        var vfRegex = new Regex(@":VariableFont.(\w+)");

        foreach (var xaml in XamlFiles)
        {
            if (!File.Exists(xaml.ItemSpec)) continue;

            var text = File.ReadAllText(xaml.ItemSpec);

            // Valida cada linha que tem vf:VariableFont.*
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (!vfRegex.IsMatch(lines[i])) continue;

                // Procura FontFamily no mesmo bloco (até 10 linhas antes/depois)
                string fontName = null;
                for (int j = Math.Max(0, i - 10); j < Math.Min(lines.Length, i + 10); j++)
                {
                    var m = fontRegex.Match(lines[j]);
                    if (m.Success) { fontName = m.Groups[1].Value; break; }
                }

                if (fontName == null)
                {
                    Log.LogWarning($"[VF] Line {i + 1}: Could not find FontFamily near VariableFont usage. Skipping.");
                    continue;
                }

                if (!fontAxes.TryGetValue(fontName, out var axes))
                {
                    // Normaliza: remove hífens, underscores e espaços para comparar
                    var normalizedSearch = fontName.Replace("-", "").Replace("_", "").Replace(" ", "");
    
                    var fuzzyKey = fontAxes.Keys.FirstOrDefault(k => 
                        k.Replace("-", "").Replace("_", "").Replace(" ", "")
                            .Equals(normalizedSearch, StringComparison.OrdinalIgnoreCase));

                    if (fuzzyKey != null)
                    {
                        axes = fontAxes[fuzzyKey];
                        Log.LogMessage(MessageImportance.Normal, $"[VF] Fuzzy matched '{fontName}' -> '{fuzzyKey}'");
                    }
                    else
                    {
                        Log.LogWarning($"[VF] Font '{fontName}' not found in MauiFont list. Skipping (system font or dynamic).");
                        continue;
                    }
                }
                
                Log.LogWarning($"[VF DEBUG] Validating '{fontName}' -> axes.Count={axes.Count}");
                
                if (axes.Count == 0)
                {
                    Log.LogError(null, "VF002", null, xaml.ItemSpec, i + 1, 0, i + 1, 0,
                        $"Font '{fontName}' is not a variable font. Cannot use VariableFont properties.");
                    continue;
                }

                // Valida cada eixo usado
                var axisMatches = vfRegex.Matches(lines[i]);
                foreach (Match axis in axisMatches)
                {
                    var prop = axis.Groups[1].Value;
                    var tag = prop switch
                    {
                        "ExtrusionDepth" => "EDPT",
                        "EdgeHighlight"  => "EHLT",
                        "Weight"         => "wght",
                        _                => null
                    };

                    if (tag != null && !axes.Contains(tag))
                    {
                        Log.LogError(null, "VF004", null, xaml.ItemSpec, i + 1, 0, i + 1, 0,
                            $"Font '{fontName}' does not support axis '{tag}' (VariableFont.{prop}).");
                    }
                }
            }
        }

        return !Log.HasLoggedErrors;
    }
}
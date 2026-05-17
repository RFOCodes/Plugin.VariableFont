#if ANDROID
using System.Collections.Concurrent;

namespace Plugin.VariableFont.Helpers;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
internal static class FontAxisValidator
{
   // Supported axes per extracted file path — read once from the fvar table.
   private static readonly ConcurrentDictionary<string, Lazy<HashSet<string>?>> _axisCache = new();
   // Keys already warned: "filePath|axisTag" — prevents duplicate warnings.
   private static readonly ConcurrentDictionary<string, bool> _warned = new();

   // Maps OpenType axis tag → VariableFont property name (matches iOS format).
   private static readonly Dictionary<string, string> _tagToPropertyName = new()
   {
      ["wght"] = "Weight",
      ["wdth"] = "Width",
      ["FILL"] = "Fill",
      ["opsz"] = "OpticalSize",
      ["GRAD"] = "Grade",
      ["slnt"] = "Slant",
      ["CRSV"] = "Cursive",
      ["ELSH"] = "ElementShape",
      ["ELXP"] = "ElementExpansion",
      ["ROND"] = "Roundness",
      ["ital"] = "Italic",
      ["WONK"] = "Wonky",
      ["ARRR"] = "ARRetinalResolution",
      ["YTAS"] = "AscenderHeight",
      ["BLED"] = "Bleed",
      ["BNCE"] = "Bounce",
      ["CASL"] = "Casual",
      ["CTRS"] = "Contrast",
      ["XTRA"] = "CounterWidth",
      ["YTDE"] = "DescenderDepth",
      ["EHLT"] = "EdgeHighlight",
      ["ELGR"] = "ElementGrid",
      ["EDPT"] = "ExtrusionDepth",
      ["YTFI"] = "FigureHeight",
      ["FLAR"] = "Flare",
      ["XELA"] = "HorizontalElementAlignment",
      ["XPN1"] = "HorizontalPositionOfPaint1",
      ["XPN2"] = "HorizontalPositionOfPaint2",
      ["HEXP"] = "HyperExpansion",
      ["INFM"] = "Informality",
      ["YTLC"] = "LowercaseHeight",
      ["MONO"] = "Monospace",
      ["MORF"] = "Morph",
      ["XROT"] = "RotationInX",
      ["YROT"] = "RotationInY",
      ["ZROT"] = "RotationInZ",
      ["SCAN"] = "Scanlines",
      ["SHLN"] = "ShadowLength",
      ["SHRP"] = "Sharpness",
      ["SZP1"] = "SizeOfPaint1",
      ["SZP2"] = "SizeOfPaint2",
      ["SOFT"] = "Softness",
      ["SPAC"] = "Spacing",
      ["XOPQ"] = "ThickStroke",
      ["YOPQ"] = "ThinStroke",
      ["YTUC"] = "UppercaseHeight",
      ["YELA"] = "VerticalElementAlignment",
      ["YEXT"] = "VerticalExtension",
      ["YPN1"] = "VerticalPositionOfPaint1",
      ["YPN2"] = "VerticalPositionOfPaint2",
      ["VOLM"] = "Volume",
      ["YEAR"] = "Year",
   };

   internal static void ValidateAndWarn(string filePath, string fontAlias, string? variationString)
   {
      var supported = GetSupportedAxes(filePath);

      if (supported is null)
      {
         if (_warned.TryAdd($"{filePath}|<noaxes>", true))
            Log($"WARNING: '{fontAlias}' is not a variable font. VariableFont properties will be ignored.");
         return;
      }

      if (string.IsNullOrEmpty(variationString)) return;

      foreach (var tag in ParseTags(variationString))
      {
         if (!supported.Contains(tag) && _warned.TryAdd($"{filePath}|{tag}", true))
         {
            var propName = _tagToPropertyName.TryGetValue(tag, out var n) ? n : tag;
            Log($"WARNING: '{fontAlias}' does not support 'VariableFont.{propName}'. Property will be ignored.");
         }
      }
   }

   private static HashSet<string>? GetSupportedAxes(string filePath)
      => _axisCache.GetOrAdd(filePath, _ => new Lazy<HashSet<string>?>(() => ReadFvarAxes(filePath))).Value;

   // "'wght' 700, 'FILL' 1" → ["wght", "FILL"]
   private static IEnumerable<string> ParseTags(string variationString)
   {
      foreach (var part in variationString.Split(','))
      {
         var t = part.TrimStart();
         if (t.Length >= 6 && t[0] == '\'')
            yield return t.Substring(1, 4);
      }
   }

   // Reads the OpenType fvar table directly from the font file.
   // Works on all API levels (no android.graphics.fonts.Font needed).
   private static HashSet<string>? ReadFvarAxes(string filePath)
   {
      try
      {
         using var stream = System.IO.File.OpenRead(filePath);
         using var br = new System.IO.BinaryReader(stream);

         // sfVersion: 0x00010000 = TrueType, 0x4F54544F = 'OTTO' (CFF/OTF)
         var sfVersion = ReadU32(br);
         if (sfVersion != 0x00010000 && sfVersion != 0x4F54544F)
            return null;

         var numTables = ReadU16(br);
         br.BaseStream.Seek(6, System.IO.SeekOrigin.Current); // searchRange + entrySelector + rangeShift

         // Walk the table directory to find 'fvar'.
         uint fvarOffset = 0;
         for (int i = 0; i < numTables && fvarOffset == 0; i++)
         {
            var tag = System.Text.Encoding.ASCII.GetString(br.ReadBytes(4));
            br.BaseStream.Seek(4, System.IO.SeekOrigin.Current); // checkSum (skip)
            var offset = ReadU32(br);
            br.BaseStream.Seek(4, System.IO.SeekOrigin.Current); // length (skip)

            if (tag == "fvar")
               fvarOffset = offset;
         }

         if (fvarOffset == 0) return null; // no fvar → not a variable font

         // Parse fvar header.
         br.BaseStream.Seek(fvarOffset, System.IO.SeekOrigin.Begin);
         ReadU16(br); // majorVersion
         ReadU16(br); // minorVersion
         var axesArrayOffset = ReadU16(br); // offset from table start to first axis record
         ReadU16(br); // reserved
         var axisCount = ReadU16(br);
         var axisSize  = ReadU16(br); // always 20 per spec

         if (axisCount == 0) return null;

         br.BaseStream.Seek(fvarOffset + axesArrayOffset, System.IO.SeekOrigin.Begin);

         var axes = new HashSet<string>(axisCount);
         for (int i = 0; i < axisCount; i++)
         {
            // Each VariationAxisRecord: tag(4) + minValue(4) + defaultValue(4) + maxValue(4) + flags(2) + nameID(2) = 20 bytes
            var axisTag = System.Text.Encoding.ASCII.GetString(br.ReadBytes(4));
            br.BaseStream.Seek(axisSize - 4, System.IO.SeekOrigin.Current);
            axes.Add(axisTag);
         }

         return axes.Count > 0 ? axes : null;
      }
      catch { return null; }
   }

   private static ushort ReadU16(System.IO.BinaryReader br)
   {
      var b = br.ReadBytes(2);
      return (ushort)((b[0] << 8) | b[1]);
   }

   private static uint ReadU32(System.IO.BinaryReader br)
   {
      var b = br.ReadBytes(4);
      return (uint)((b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3]);
   }

   private static void Log(string msg) =>
      System.Diagnostics.Debug.WriteLine($"[VariableFont] {msg}");
}
#endif
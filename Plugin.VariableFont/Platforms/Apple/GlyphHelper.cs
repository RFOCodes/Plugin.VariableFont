#if IOS || MACCATALYST
using System;
using System.Runtime.InteropServices;
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Controls;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

public static class GlyphHelper
{
    public static UIImage? RenderVariableGlyph(
        string glyph,
        string? fontFamily,
        UIColor color,
        NFloat scale,
        FontImageSource source)
    {
        var fontName = ResolvePostScriptName(fontFamily) ?? "-apple-system";
        var descriptor = UIFontDescriptor
            .FromName(fontName, (NFloat)source.Size)
            .CreateWithAttributes(new NSDictionary(BuildVariationHelper<FontImageSource>.VariationKey, BuildVariationHelper<FontImageSource>.BuildVariationSettings(source)));

        var font = UIFont.FromDescriptor(descriptor,(NFloat)source.Size);

        return RenderGlyph(glyph, font, color, (NFloat)source.Size, scale);
    }

    private static UIImage? RenderGlyph(string glyph, UIFont font, UIColor color, NFloat size, NFloat scale)
    {
        if (string.IsNullOrEmpty(glyph))
            return null;
        
        var imageSize = new CGSize(size, size);

        var format = new UIGraphicsImageRendererFormat { Scale = scale, Opaque = false };
        var renderer = new UIGraphicsImageRenderer(imageSize, format);

        var attributes = new UIStringAttributes
        {
            Font = font,
            ForegroundColor = color
        };

        var nsGlyph = (NSString)glyph;
        var textSize = nsGlyph.GetSizeUsingAttributes(attributes);

        var point = new CGPoint(
            (imageSize.Width - textSize.Width) / 2,
            (imageSize.Height - textSize.Height) / 2);

        nsGlyph.DrawString(point, attributes);

        var attributed = new NSAttributedString(nsGlyph, attributes);

        return renderer.CreateImage(context =>
        {
            nsGlyph.DrawString(point, attributes);
        });
    }

    private static string? ResolvePostScriptName(string? alias)
    {
        if (alias is null) return null;

        foreach (var family in UIFont.FamilyNames)
            foreach (var name in UIFont.FontNamesForFamilyName(family))
                if (name.Contains(alias, StringComparison.OrdinalIgnoreCase) ||
                    alias.Contains(name, StringComparison.OrdinalIgnoreCase))
                    return name;

        return alias;
    }
}
#endif
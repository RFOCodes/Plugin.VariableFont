using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Plugin.VariableFont.TestHost.WinUI;

internal static class VisualTreeDump
{
   public static string Dump(DependencyObject root)
   {
      var sb = new StringBuilder();
      Walk(root, 0, sb);
      return sb.ToString();
   }

   private static void Walk(DependencyObject node, int depth, StringBuilder sb)
   {
      var line = new StringBuilder(new string(' ', depth * 2)).Append(node.GetType().Name);
      if (node is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name)) line.Append(" #").Append(fe.Name);
      switch (node)
      {
         case TextBlock tb:
            line.Append($" text='{tb.Text}' ff='{tb.FontFamily?.Source}' fw={tb.FontWeight.Weight} fs={tb.FontSize} st={tb.FontStretch}");
            break;
         case FontIcon fi:
            line.Append($" glyph='{fi.Glyph}' ff='{fi.FontFamily?.Source}' fw={fi.FontWeight.Weight} fs={fi.FontSize}");
            break;
         case Microsoft.UI.Xaml.Controls.Image img:
            line.Append($" src={img.Source?.GetType().Name} w={img.ActualWidth} h={img.ActualHeight}");
            break;
         case Control c:
            line.Append($" ff='{c.FontFamily?.Source}' fw={c.FontWeight.Weight} fs={c.FontSize}");
            break;
      }
      if (node is FrameworkElement f2)
      {
         line.Append($" [{f2.ActualWidth:0}x{f2.ActualHeight:0}]");
         if (f2.DataContext is { } dc && (VisualTreeHelper.GetParent(f2) is not FrameworkElement pf || !ReferenceEquals(pf.DataContext, dc)))
            line.Append($" dc={dc.GetType().FullName}");
      }
      sb.AppendLine(line.ToString());
      var n = VisualTreeHelper.GetChildrenCount(node);
      for (var i = 0; i < n; i++) Walk(VisualTreeHelper.GetChild(node, i), depth + 1, sb);
   }
}

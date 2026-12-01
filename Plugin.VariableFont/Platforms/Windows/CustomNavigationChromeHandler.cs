#if WINDOWS
namespace Plugin.VariableFont;

/// <summary>NavigationPage title, TabbedPage tabs, toolbar items, Shell flyout icon and search box.</summary>
internal static class CustomNavigationChromeHandler
{
   public static void Apply(BindableObject? element) => WindowsChromeStyler.Refresh(element as Element);
}
#endif

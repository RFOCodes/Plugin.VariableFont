namespace Plugin.VariableFont.Helpers;

/// <summary>
/// Decides which element's VariableFont properties style each piece of navigation chrome
/// (title bar, tabs, toolbar items, Shell flyout icon and search box). Shared by every platform.
/// </summary>
internal static class ChromeSources
{
   /// <summary>The visible chain of a window's pages.</summary>
   /// <param name="Title">Element whose properties style the title bar: the innermost NavigationPage with
   /// VariableFont properties on the visible chain, else the Shell when it has them.</param>
   /// <param name="Shell">The Shell on the chain, if any.</param>
   /// <param name="Leaf">The page currently shown (its toolbar items and search handler are visible).</param>
   internal readonly record struct Chain(BindableObject? Title, Shell? Shell, Page? Leaf);

   public static Chain Resolve(Page? root)
   {
      BindableObject? title = null;
      Shell? shell = null;
      var page = root;

      for (var guard = 0; page is not null && guard < 32; guard++)
      {
         switch (page)
         {
            case Shell s:
               shell = s;
               if (title is null && VariableFont.HasAnyProperty(s)) title = s;
               page = s.CurrentPage;
               continue;
            case NavigationPage n:
               if (VariableFont.HasAnyProperty(n)) title = n;
               page = n.CurrentPage;
               continue;
            case TabbedPage t:
               page = t.CurrentPage;
               continue;
            case FlyoutPage f:
               page = f.Detail;
               continue;
         }
         break;
      }

      return new Chain(title, shell, page);
   }

   /// <summary>The element that styles a TabbedPage tab: the child page, else its TabbedPage.</summary>
   public static BindableObject? TabStyle(Page tab) =>
      VariableFont.HasAnyProperty(tab) ? tab
      : tab.Parent is TabbedPage tabs && VariableFont.HasAnyProperty(tabs) ? tabs
      : null;

   /// <summary>The variable FontImageSource of a toolbar item, tab page or Shell flyout icon, if any.</summary>
   public static FontImageSource? VariableIcon(ImageSource? source) =>
      source is FontImageSource icon && VariableFont.HasAnyProperty(icon) ? icon : null;

   /// <summary>
   /// The Shell back button behavior of <paramref name="page"/> when it styles the button: VariableFont
   /// properties for its TextOverride, or a variable FontImageSource as its IconOverride.
   /// </summary>
   public static BackButtonBehavior? BackButton(Page? page) =>
      page is not null && Shell.GetBackButtonBehavior(page) is { } behavior &&
      (VariableFont.HasAnyProperty(behavior) || VariableIcon(behavior.IconOverride) is not null)
         ? behavior
         : null;

   /// <summary>Whether <paramref name="element"/> is chrome styled by the navigation stylers.</summary>
   public static bool IsChrome(BindableObject element) => element switch
   {
      NavigationPage or TabbedPage or ToolbarItem or SearchHandler or BackButtonBehavior => true,
      Page { Parent: TabbedPage } => true,
      _ => false
   };
}

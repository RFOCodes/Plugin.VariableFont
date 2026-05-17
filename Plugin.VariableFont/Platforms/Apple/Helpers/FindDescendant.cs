#if IOS || MACCATALYST
namespace Plugin.VariableFont.Helpers;

public static class FindDescendant
{
   public static TView? Find<TView>(UIKit.UIView view) where TView : UIKit.UIView
   {
      if (view is TView typedView)
         return typedView;

      foreach (var subview in view.Subviews)
      {
         var result = Find<TView>(subview);
         if (result is not null)
            return result;
      }

      return null;
   }
}
#endif

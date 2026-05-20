using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Plugin.VariableFont.Sample.Views;

public partial class MainPage : ContentPage
{
   
   public MainPage()
   {
      InitializeComponent();
      //VariableFont.SetFill(fisTest, false);
   }

   private void Button_OnClicked(object? sender, EventArgs e)
   {
      var rnd = new Random();
      /*
      var number = rnd.Next(1, 1000);
      VariableFont.SetFill(fisTest, !VariableFont.GetFill(fisTest));
      VariableFont.SetWeight(fisTest, number);
      */
      
      //var animation = new Animation(v => VariableFont.SetWeight(edtTest, (float)v), 1, 1000);
      //animation.Commit(this, "Botao", length:1000);
      
      var animation = new Animation(v =>
      {
         var number = rnd.Next(0, 100);
         VariableFont.SetElementExpansion(lbl1, (int)number);
         VariableFont.SetElementShape(lbl1, (int)number);
      }, 1, 1000);
      animation.Commit(this, "Label1", length:2000);
   }

   private void Button2_OnClicked(object? sender, EventArgs e)
   {
      //VariableFont.SetFill(fisTest2, !VariableFont.GetFill(fisTest2));
      var animation = new Animation(v =>
      {
         VariableFont.SetWeight(edt1, (float)v);
      }, 1, 1000);
      animation.Commit(this, "Editor1", length:2000);
   }

   private void ImageButton_OnClicked(object? sender, EventArgs e)
   {
      VariableFont.SetFill(fis1, !VariableFont.GetFill(fis1));
   }
}
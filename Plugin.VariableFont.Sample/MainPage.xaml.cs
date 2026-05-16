using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Plugin.VariableFont.Sample;

public partial class MainPage : ContentPage
{
   
   public MainPage()
   {
      InitializeComponent();
      //VariableFont.SetFill(fisTest, false);
   }

   private void Button_OnClicked(object? sender, EventArgs e)
   {
      /*
      var rnd = new Random();
      var number = rnd.Next(1, 1000);
      VariableFont.SetFill(fisTest, !VariableFont.GetFill(fisTest));
      edtTest.Text = number.ToString();
      VariableFont.SetWeight(fisTest, number);
      */
      //var animation = new Animation(v => VariableFont.SetWeight(edtTest, (float)v), 1, 1000);
      //animation.Commit(this, "Botao", length:1000);
   }

   private void Button2_OnClicked(object? sender, EventArgs e)
   {
      //VariableFont.SetFill(fisTest2, !VariableFont.GetFill(fisTest2));
   }
}
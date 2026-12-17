using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

partial class Shelf
{
    static void DarkInput(Control field)
    {
        field.FontSize = 16;
        field.Foreground = Brushes.White;
        field.Background = B("#101621");
        field.BorderBrush = B("#8393AC");
        field.Padding = new Thickness(11, 8, 11, 8);
        field.VerticalContentAlignment = VerticalAlignment.Center;
        field.MinHeight = 42;
        field.Template = (ControlTemplate)XamlReader.Parse("""
  <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control">
    <Border x:Name="Frame" CornerRadius="8" BorderThickness="1" Background="{TemplateBinding Background}"
       BorderBrush="{TemplateBinding BorderBrush}" SnapsToDevicePixels="True">
      <ScrollViewer x:Name="PART_ContentHost" Focusable="False" Background="Transparent"
         HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Hidden"/>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property="IsMouseOver" Value="True">
        <Setter TargetName="Frame" Property="BorderBrush" Value="#BFCEE4"/>
      </Trigger>
      <Trigger Property="IsKeyboardFocusWithin" Value="True">
        <Setter TargetName="Frame" Property="BorderBrush" Value="#8DD8FF"/>
        <Setter TargetName="Frame" Property="Background" Value="#152438"/>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  """);
        if (field is TextBox t) { t.CaretBrush = Brushes.White; t.SelectionBrush = B("#28599A"); t.SelectionOpacity = 1; t.SelectionTextBrush = Brushes.White; }
        if (field is PasswordBox p) { p.CaretBrush = Brushes.White; p.SelectionBrush = B("#28599A"); p.SelectionOpacity = 1; p.SelectionTextBrush = Brushes.White; }
    }
}

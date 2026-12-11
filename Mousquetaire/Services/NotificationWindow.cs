using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Mousquetaire.Services;

internal sealed class NotificationWindow : Window
{
    public NotificationWindow(Window owner, string title, string message)
    {
        Owner = owner;
        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;

        Content = CreateContent(title, message);
    }

    private UIElement CreateContent(string title, string message)
    {
        Border container = new()
        {
            Margin = new Thickness(12),
            Background = Brushes.White,
            BorderBrush = Brush("#E5E7EB"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Effect = new DropShadowEffect
            {
                BlurRadius = 20,
                ShadowDepth = 2,
                Opacity = 0.2
            }
        };

        Grid layout = new();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        Border header = new()
        {
            Padding = new Thickness(20, 16, 14, 16),
            Background = Brush("#D94853"),
            CornerRadius = new CornerRadius(11, 11, 0, 0)
        };
        Grid headerLayout = new();
        headerLayout.ColumnDefinitions.Add(new ColumnDefinition());
        headerLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerLayout.Children.Add(new TextBlock
        {
            Text = title,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Button closeButton = new()
        {
            Content = "×",
            Width = 30,
            Height = 30,
            Margin = new Thickness(12, 0, 0, 0),
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brushes.White,
            FontSize = 22,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        closeButton.Click += (_, _) => Close();
        Grid.SetColumn(closeButton, 1);
        headerLayout.Children.Add(closeButton);
        header.Child = headerLayout;
        layout.Children.Add(header);

        StackPanel body = new() { Margin = new Thickness(22, 18, 22, 10) };
        body.Children.Add(new TextBlock
        {
            Text = "Demandes à traiter",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#25343B"),
            Margin = new Thickness(0, 0, 0, 10)
        });

        StackPanel requestList = new();
        string[] requests = message.Split(
            Environment.NewLine,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string line in requests.Take(3))
        {
            string request = line.TrimStart('•', ' ', '\t');
            Grid requestLayout = new() { VerticalAlignment = VerticalAlignment.Center };
            requestLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            requestLayout.ColumnDefinitions.Add(new ColumnDefinition());
            requestLayout.Children.Add(new Ellipse
            {
                Width = 7,
                Height = 7,
                Margin = new Thickness(0, 0, 10, 0),
                Fill = Brush("#D94853"),
                VerticalAlignment = VerticalAlignment.Center
            });
            TextBlock requestText = new()
            {
                Text = request,
                FontSize = 13,
                Foreground = Brush("#25343B"),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(requestText, 1);
            requestLayout.Children.Add(requestText);
            Border requestCard = new()
            {
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 7),
                Background = Brush("#F9FAFB"),
                BorderBrush = Brush("#F3F4F6"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Child = requestLayout
            };
            requestList.Children.Add(requestCard);
        }

        int demandesSupplementaires = requests.Length - 3;
        if (demandesSupplementaires > 0)
        {
            requestList.Children.Add(new TextBlock
            {
                Text = $"+ {demandesSupplementaires} autre(s) demande(s)",
                Margin = new Thickness(2, 2, 0, 0),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush("#6B7280")
            });
        }

        ScrollViewer requestScroll = new()
        {
            Content = requestList,
            MaxHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        body.Children.Add(requestScroll);
        body.Children.Add(new TextBlock
        {
            Text = "Ouvrez « Demandes de palettes » pour consulter et traiter les demandes.",
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12,
            Foreground = Brush("#6B7280"),
            TextWrapping = TextWrapping.Wrap
        });
        Grid.SetRow(body, 1);
        layout.Children.Add(body);

        StackPanel footer = new()
        {
            Margin = new Thickness(22, 4, 22, 18),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        Button okButton = new()
        {
            Content = "Compris",
            MinWidth = 100,
            Padding = new Thickness(16, 8, 16, 8),
            Background = Brush("#D94853"),
            BorderThickness = new Thickness(0),
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            IsDefault = true
        };
        okButton.Click += (_, _) => Close();
        footer.Children.Add(okButton);
        Grid.SetRow(footer, 2);
        layout.Children.Add(footer);

        container.Child = layout;
        return container;
    }

    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));
}

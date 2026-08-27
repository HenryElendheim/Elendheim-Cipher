using System.Windows;
using System.Windows.Controls;

namespace ElendheimCipher;

public partial class MainWindow : Window
{
    // Stops the two boxes from re-translating each other in a loop
    private bool _syncing;

    public MainWindow()
    {
        InitializeComponent();

        AlphabetItems.ItemsSource = ElendianCipher.AlphabetBook;
        RuleItems.ItemsSource = ElendianCipher.RuleBook;
    }

    private void EnglishBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing) return;
        _syncing = true;
        ElendianBox.Text = ElendianCipher.EnglishToElendian(EnglishBox.Text);
        _syncing = false;
    }

    private void ElendianBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing) return;
        _syncing = true;
        EnglishBox.Text = ElendianCipher.ElendianToEnglish(ElendianBox.Text);
        _syncing = false;
    }

    private void AlphabetToggle_Click(object sender, RoutedEventArgs e) =>
        Toggle(AlphabetPanel, AlphabetToggle, "Alphabet");

    private void RulesToggle_Click(object sender, RoutedEventArgs e) =>
        Toggle(RulesPanel, RulesToggle, "Rules");

    private static void Toggle(UIElement panel, ContentControl button, string label)
    {
        var showing = panel.Visibility == Visibility.Visible;
        panel.Visibility = showing ? Visibility.Collapsed : Visibility.Visible;
        button.Content = showing ? $"▶ Show {label}" : $"▼ Hide {label}";
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Notchy.App;

internal sealed record NotchyPageDefinition(
    string Id,
    string Status,
    string FirstLabel,
    string FirstValue,
    string SecondLabel,
    string SecondValue,
    string ThirdLabel,
    string ThirdValue);

internal static class NotchyPageRegistry
{
    public static IReadOnlyList<NotchyPageDefinition> Pages { get; } =
    [
        new("overview", "AT A GLANCE", "MEDIA", "Ready for music", "FOCUS", "Make time count", "SYSTEM", "Hardware monitor"),
        new("music", "MUSIC", "NOW PLAYING", "No active media session", "SOURCE", "Windows media", "LYRICS", "Available when supported"),
        new("focus", "FOCUS", "POMODORO", "Ready to focus", "TODAY", "Focus sessions", "BREAK", "Take a short pause"),
        new("system", "SYSTEM", "PROCESSOR", "CPU monitor · coming next", "MEMORY", "RAM monitor · coming next", "DEVICE", "Windows system status")
    ];

    public static NotchyPageDefinition Get(string? id) =>
        Pages.FirstOrDefault(page => page.Id == id) ?? Pages[0];
}

internal sealed class NotchySettings
{
    public string SelectedPageId { get; set; } = "overview";
}

internal sealed class NotchySettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Notchy",
        "settings.json");

    public async Task<NotchySettings> LoadAsync()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new NotchySettings();

            string json = await File.ReadAllTextAsync(SettingsPath);
            return JsonSerializer.Deserialize<NotchySettings>(json) ?? new NotchySettings();
        }
        catch (IOException)
        {
            return new NotchySettings();
        }
        catch (JsonException)
        {
            return new NotchySettings();
        }
    }

    public async Task SaveAsync(NotchySettings settings)
    {
        string? directory = Path.GetDirectoryName(SettingsPath);
        if (directory is not null)
            Directory.CreateDirectory(directory);

        string json = JsonSerializer.Serialize(settings, JsonOptions);
        await File.WriteAllTextAsync(SettingsPath, json);
    }
}

public sealed partial class MainWindow
{
    private readonly NotchySettingsStore _settingsStore = new();
    private string _selectedPageId = "overview";

    private async void InitializePageNavigation()
    {
        NotchySettings settings = await _settingsStore.LoadAsync();
        SelectPage(settings.SelectedPageId, persist: false);
    }

    private async void OnPageTabClicked(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string pageId)
            return;

        SelectPage(pageId, persist: true);
        await _settingsStore.SaveAsync(new NotchySettings { SelectedPageId = _selectedPageId });
    }

    private void SelectPage(string pageId, bool persist)
    {
        NotchyPageDefinition page = NotchyPageRegistry.Get(pageId);
        _selectedPageId = page.Id;

        StateText.Text = page.Status;
        CardOneLabel.Text = page.FirstLabel;
        CardOneValue.Text = page.FirstValue;
        CardTwoLabel.Text = page.SecondLabel;
        CardTwoValue.Text = page.SecondValue;
        CardThreeLabel.Text = page.ThirdLabel;
        CardThreeValue.Text = page.ThirdValue;

        if (persist)
            _ = _settingsStore.SaveAsync(new NotchySettings { SelectedPageId = _selectedPageId });
    }
}

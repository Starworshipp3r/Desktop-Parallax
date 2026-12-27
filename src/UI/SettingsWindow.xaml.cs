using System;
using System.Windows;

namespace Parallax;

internal partial class SettingsWindow : Window
{
    readonly Engine engine;
    readonly Action changed;
    readonly Action<bool> startup;
    bool updating;

    internal SettingsWindow(Engine engine, Action changed, Action<bool> startup)
    {
        this.engine = engine;
        this.changed = changed;
        this.startup = startup;
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        LoadValues();
        foreach (var slider in new[] { Horizontal, Vertical, Smoothing, Zoom })
            slider.ValueChanged += (_, _) => Apply();
        foreach (var box in new[] { Covered, Fullscreen, Center })
            box.Click += (_, _) => Apply();
        ColoredTrayIcon.Checked += (_, _) => Apply();
        ColoredTrayIcon.Unchecked += (_, _) => Apply();
        Rate.SelectionChanged += (_, _) => Apply();
        Login.Click += (_, _) => startup(Login.IsChecked == true);
    }

    internal void SyncStartup() => Login.IsChecked = Startup.Enabled;

    void LoadValues()
    {
        updating = true;
        var o = engine.Settings;
        Horizontal.Value = o.Horizontal;
        Vertical.Value = o.Vertical;
        Smoothing.Value = o.Smoothing;
        Zoom.Value = o.Zoom;
        Rate.SelectedIndex = o.Fps == 30 ? 0 : o.Fps == 60 ? 1 : 2;
        Covered.IsChecked = o.Obscured;
        Fullscreen.IsChecked = o.Fullscreen;
        Center.IsChecked = o.Center;
        ColoredTrayIcon.IsChecked = o.ColoredTrayIcon;
        SyncStartup();
        updating = false;
    }

    void Apply()
    {
        if (updating) return;
        var o = engine.Settings;
        o.Horizontal = (int)Horizontal.Value;
        o.Vertical = (int)Vertical.Value;
        o.Smoothing = (int)Smoothing.Value;
        o.Zoom = (int)Zoom.Value;
        o.Fps = Rate.SelectedIndex == 0 ? 30 : Rate.SelectedIndex == 1 ? 60 : 120;
        o.Obscured = Covered.IsChecked == true;
        o.Fullscreen = Fullscreen.IsChecked == true;
        o.Center = Center.IsChecked == true;
        o.ColoredTrayIcon = ColoredTrayIcon.IsChecked == true;
        changed();
    }

    void Reset(object sender, RoutedEventArgs e)
    {
        engine.Settings = new Options { Enabled = engine.Settings.Enabled };
        startup(false);
        LoadValues();
        changed();
    }

    void Done(object sender, RoutedEventArgs e) => Close();
}

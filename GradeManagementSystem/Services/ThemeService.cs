using Microsoft.Maui.Storage;

namespace GradeManagementSystem.Services;

public sealed class ThemeService
{
    private const string PreferenceKey = "application-theme";
    private bool _initialized;

    public const string LightTheme = "light";
    public const string DarkTheme = "dark";

    public string CurrentTheme { get; private set; } = LightTheme;

    public bool IsDarkMode => CurrentTheme == DarkTheme;

    public string ToggleLabel => IsDarkMode ? "Switch to light mode" : "Switch to dark mode";

    public event Func<Task>? ThemeChanged;

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        var savedTheme = Preferences.Default.Get(PreferenceKey, LightTheme);
        CurrentTheme = savedTheme == DarkTheme ? DarkTheme : LightTheme;
        _initialized = true;
    }

    public async Task ToggleThemeAsync()
    {
        var nextTheme = IsDarkMode ? LightTheme : DarkTheme;
        Preferences.Default.Set(PreferenceKey, nextTheme);
        CurrentTheme = nextTheme;

        if (ThemeChanged is not null)
        {
            await ThemeChanged.Invoke();
        }
    }
}

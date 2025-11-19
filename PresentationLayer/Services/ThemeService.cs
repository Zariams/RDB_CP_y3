using System;
using Microsoft.JSInterop;

namespace PresentationLayer.Services;

public class ThemeService : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private IJSObjectReference? _module;

    public event EventHandler<string>? ThemeChanged;
    public string CurrentTheme { get; private set; } = "light";

    public ThemeService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync()
    {
        try
        {
            _module = await _jsRuntime.InvokeAsync<IJSObjectReference>(
                "import", "./js/theme.js");

            // Check if theme is stored in localStorage
            var storedTheme = await _module.InvokeAsync<string>("getStoredTheme");
            
            // Check system preference if no stored theme
            if (string.IsNullOrEmpty(storedTheme))
            {
                var prefersDark = await _module.InvokeAsync<bool>("prefersDarkMode");
                storedTheme = prefersDark ? "dark" : "light";
            }

            CurrentTheme = storedTheme;
            await SetThemeAsync(storedTheme, skipStorage: true);
        }
        catch (JSDisconnectedException)
        {
            // Connection lost, fallback to light theme
            CurrentTheme = "light";
        }
        catch (Exception)
        {
            // Fallback to light theme if JS module fails to load
            CurrentTheme = "light";
        }
    }

    public async Task SetThemeAsync(string theme, bool skipStorage = false)
    {
        if (theme != "light" && theme != "dark")
            theme = "light";

        CurrentTheme = theme;

        // Ensure module is loaded
        if (_module == null)
        {
            try
            {
                _module = await _jsRuntime.InvokeAsync<IJSObjectReference>(
                    "import", "./js/theme.js");
            }
            catch (JSDisconnectedException)
            {
                // Connection lost, still update CurrentTheme and fire event
                ThemeChanged?.Invoke(this, theme);
                return;
            }
            catch (Exception)
            {
                // If module fails to load, still update CurrentTheme and fire event
                ThemeChanged?.Invoke(this, theme);
                return;
            }
        }

        try
        {
            await _module.InvokeVoidAsync("setTheme", theme, skipStorage);
        }
        catch (JSDisconnectedException)
        {
            // Connection lost, still update CurrentTheme and fire event
        }
        catch (Exception)
        {
            // If JS call fails, still update CurrentTheme and fire event
        }

        ThemeChanged?.Invoke(this, theme);
    }

    public async Task ToggleThemeAsync()
    {
        var newTheme = CurrentTheme == "light" ? "dark" : "light";
        await SetThemeAsync(newTheme);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module != null)
        {
            try
        {
            await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Connection already lost, nothing to dispose
            }
            catch (ObjectDisposedException)
            {
                // Already disposed, ignore
            }
        }
    }
}


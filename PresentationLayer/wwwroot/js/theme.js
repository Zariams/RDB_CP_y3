export function getStoredTheme() {
    try {
        return localStorage.getItem('theme') || '';
    } catch {
        return '';
    }
}

export function setStoredTheme(theme) {
    try {
        localStorage.setItem('theme', theme);
    } catch {
        // Ignore storage errors
    }
}

export function prefersDarkMode() {
    try {
        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
    } catch {
        return false;
    }
}

export function setTheme(theme, skipStorage = false) {
    if (!skipStorage) {
        setStoredTheme(theme);
    }

    const html = document.documentElement;
    html.setAttribute('data-theme', theme);
    html.classList.remove('theme-light', 'theme-dark');
    html.classList.add(`theme-${theme}`);
}


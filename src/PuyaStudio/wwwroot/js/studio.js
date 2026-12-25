window.puyaStudio = {
    getTheme: function () {
        try {
            return localStorage.getItem('puyastudio.theme') || 'light';
        } catch {
            return 'light';
        }
    },
    setTheme: function (mode) {
        try {
            localStorage.setItem('puyastudio.theme', mode);
        } catch { }
        document.documentElement.setAttribute('data-bui-theme', mode);
    },
    registerShortcuts: function (dotNetRef) {
        if (window._puyaShortcutHandler) {
            window.removeEventListener('keydown', window._puyaShortcutHandler);
        }
        window._puyaShortcutHandler = function (e) {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                dotNetRef.invokeMethodAsync('OpenCommandPaletteFromJs');
            }
        };
        window.addEventListener('keydown', window._puyaShortcutHandler);
    },
    unregisterShortcuts: function () {
        if (window._puyaShortcutHandler) {
            window.removeEventListener('keydown', window._puyaShortcutHandler);
            window._puyaShortcutHandler = null;
        }
    }
};

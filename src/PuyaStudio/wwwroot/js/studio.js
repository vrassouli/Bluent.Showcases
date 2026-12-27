window.puyaStudio = {
    _dockResizeObserver: null,
    _dockResizeTimers: {},
    _dockLastSizes: {},

    getItem: function (key) {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    },
    setItem: function (key, value) {
        try {
            localStorage.setItem(key, value);
        } catch { }
    },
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
    observeDockSizes: function (containerId, dotNetRef) {
        this.unobserveDockSizes();
        if (typeof ResizeObserver === 'undefined' || !containerId || !dotNetRef) {
            return;
        }

        const targets = [
            { el: document.getElementById(containerId + '-start-panel'), dockName: 'explorer', axis: 'width' },
            { el: document.getElementById(containerId + '-bottom-panel'), dockName: 'workbench', axis: 'height' }
        ].filter(t => t.el !== null);

        if (targets.length === 0) {
            return;
        }

        const self = this;
        const targetMap = new WeakMap();

        for (const t of targets) {
            targetMap.set(t.el, t);
            const dockEl = t.el.querySelector('.bui-dock-container');
            if (dockEl && dockEl.classList.contains('open')) {
                const isFloating = dockEl.classList.contains('floating');
                const rect = t.el.getBoundingClientRect();
                const initialSize = Math.round(t.axis === 'width' ? rect.width : rect.height);
                if (initialSize >= 40) {
                    self._dockLastSizes[t.dockName + ':' + (isFloating ? 'F' : 'P')] = initialSize;
                }
            }
        }

        const observer = new ResizeObserver(function (entries) {
            for (const entry of entries) {
                const meta = targetMap.get(entry.target);
                if (!meta) continue;

                const dockEl = entry.target.querySelector('.bui-dock-container');
                if (!dockEl || !dockEl.classList.contains('open')) continue;

                const isFloating = dockEl.classList.contains('floating');
                const rect = entry.target.getBoundingClientRect();
                const size = Math.round(meta.axis === 'width' ? rect.width : rect.height);
                if (size < 40) continue;

                const cacheKey = meta.dockName + ':' + (isFloating ? 'F' : 'P');
                if (self._dockLastSizes[cacheKey] === size) continue;

                if (self._dockResizeTimers[meta.dockName]) {
                    clearTimeout(self._dockResizeTimers[meta.dockName]);
                }

                self._dockResizeTimers[meta.dockName] = setTimeout(function () {
                    self._dockLastSizes[cacheKey] = size;
                    delete self._dockResizeTimers[meta.dockName];
                    try {
                        dotNetRef.invokeMethodAsync('OnDockSizeObserved', meta.dockName, isFloating, size).catch(function () { });
                    } catch { }
                }, 250);
            }
        });

        for (const t of targets) {
            observer.observe(t.el);
        }

        this._dockResizeObserver = observer;
    },
    unobserveDockSizes: function () {
        if (this._dockResizeObserver) {
            this._dockResizeObserver.disconnect();
            this._dockResizeObserver = null;
        }
        for (const key in this._dockResizeTimers) {
            clearTimeout(this._dockResizeTimers[key]);
        }
        this._dockResizeTimers = {};
        this._dockLastSizes = {};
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

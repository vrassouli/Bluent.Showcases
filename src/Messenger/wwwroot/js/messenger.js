window.bluentMessenger = {
    getItem: function (key) { try { return localStorage.getItem(key); } catch { return null; } },
    setItem: function (key, value) { try { localStorage.setItem(key, value); } catch { } },
    isNarrowViewport: function () { return window.innerWidth <= 820; },
    isWideViewport: function () { return window.innerWidth > 1180; },
    setDocumentLang: function (lang, dir) {
        document.documentElement.setAttribute("lang", lang);
        document.documentElement.setAttribute("dir", dir);
    },
    scrollToBottom: function (elementId) {
        const el = document.getElementById(elementId);
        if (el) {
            requestAnimationFrame(() => {
                el.scrollTop = el.scrollHeight;
            });
        }
    },
    focusElement: function (elementId) {
        const el = document.getElementById(elementId);
        if (el) {
            el.focus();
        }
    }
};

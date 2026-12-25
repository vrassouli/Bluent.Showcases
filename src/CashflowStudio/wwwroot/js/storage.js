window.cashflowStorage = {
    getItem: function (key) { try { return localStorage.getItem(key); } catch { return null; } },
    setItem: function (key, value) { try { localStorage.setItem(key, value); } catch { } },
    removeItem: function (key) { try { localStorage.removeItem(key); } catch { } },
    isNarrowViewport: function () { return window.innerWidth < 960; },
    setDocumentLang: function (lang, dir) {
        document.documentElement.setAttribute("lang", lang);
        document.documentElement.setAttribute("dir", dir);
    },
    downloadTextFile: function (fileName, content, mimeType) {
        const blob = new Blob([content], { type: mimeType || "application/json;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url; a.download = fileName;
        document.body.appendChild(a); a.click();
        document.body.removeChild(a); URL.revokeObjectURL(url);
    }
};

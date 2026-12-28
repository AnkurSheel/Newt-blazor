(() => {
    const storageKey = "networthtracker.theme";
    const root = document.documentElement;

    function readSavedTheme() {
        try {
            return localStorage.getItem(storageKey);
        } catch {
            return null;
        }
    }

    const savedTheme = readSavedTheme();
    if (savedTheme) {
        root.dataset.theme = savedTheme;
    }

    window.netWorthTrackerTheme = {
        read() {
            return root.dataset.theme ?? null;
        },

        apply(themeId) {
            root.dataset.theme = themeId;

            try {
                localStorage.setItem(storageKey, themeId);
                return true;
            } catch {
                return false;
            }
        }
    };
})();

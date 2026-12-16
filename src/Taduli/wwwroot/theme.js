(() => {
    const storageKey = "taduli-theme-preference";
    const systemQuery = matchMedia("(prefers-color-scheme: dark)");
    const validPreferences = new Set(["system", "dark", "light"]);
    let preference = "system";

    function readPreference() {
        try {
            const storedPreference = localStorage.getItem(storageKey);
            return validPreferences.has(storedPreference)
                ? storedPreference
                : "system";
        } catch (error) {
            console.warn("Taduli could not read the saved theme preference.", error);
            return "system";
        }
    }

    function applyPreference(nextPreference) {
        preference = nextPreference;
        const resolvedTheme = nextPreference === "system"
            ? (systemQuery.matches ? "dark" : "light")
            : nextPreference;

        document.documentElement.dataset.taduliTheme = resolvedTheme;
        document.documentElement.dataset.taduliThemePreference = nextPreference;
        document.body.dataset.theme = nextPreference;
        globalThis.Blazor?.theme?.setThemeMode?.(nextPreference);
    }

    function setPreference(nextPreference) {
        if (!validPreferences.has(nextPreference)) {
            throw new RangeError(`Unsupported Taduli theme preference: ${nextPreference}`);
        }

        applyPreference(nextPreference);
        try {
            localStorage.setItem(storageKey, nextPreference);
        } catch (error) {
            console.warn("Taduli could not save the theme preference.", error);
        }
    }

    systemQuery.addEventListener("change", () => {
        if (preference === "system") {
            applyPreference(preference);
        }
    });

    applyPreference(readPreference());

    window.TaduliTheme = {
        getPreference: () => preference,
        reapply: () => applyPreference(preference),
        setPreference
    };
})();

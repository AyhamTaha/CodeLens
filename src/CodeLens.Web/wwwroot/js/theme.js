// Chooses the colour theme. Loaded in the page head, so the first paint already has it.
// Until the student presses the button, the theme follows the device.
(() => {
    const key = "codelens-theme";
    const device = window.matchMedia("(prefers-color-scheme: light)");

    // Storage can be unavailable, for example when the browser blocks it. The choice then
    // lasts until the page is reloaded.
    function stored() {
        try {
            const value = localStorage.getItem(key);
            return value === "light" || value === "dark" ? value : null;
        } catch {
            return null;
        }
    }

    let chosen = stored();

    function current() {
        return chosen ?? (device.matches ? "light" : "dark");
    }

    function apply() {
        document.documentElement.dataset.theme = current();
    }

    device.addEventListener("change", apply);
    apply();

    window.codelensTheme = {
        current,
        toggle() {
            chosen = current() === "light" ? "dark" : "light";
            try {
                localStorage.setItem(key, chosen);
            } catch {
                // Not remembered; see above.
            }
            apply();
            return chosen;
        }
    };
})();

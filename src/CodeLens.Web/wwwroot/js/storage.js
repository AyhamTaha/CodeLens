// Keeps the student's code in this browser, so that a reload does not lose it. Nothing is sent
// anywhere. Storage can be blocked or full; the functions then say so instead of failing.
(() => {
    const key = "codelens-work";

    window.codelensWork = {
        load() {
            try {
                const saved = JSON.parse(localStorage.getItem(key));
                if (typeof saved?.source !== "string") {
                    return null;
                }

                const lessonId = typeof saved.lessonId === "string" ? saved.lessonId : null;
                return { source: saved.source, lessonId };
            } catch {
                return null;
            }
        },

        /** @returns {boolean} whether it was kept. */
        save(work) {
            try {
                localStorage.setItem(key, JSON.stringify(work));
                return true;
            } catch {
                return false;
            }
        }
    };
})();

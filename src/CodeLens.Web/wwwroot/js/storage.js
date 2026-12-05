// Keeps the student's code and solved marks in this browser, so that a reload does not lose it. Nothing is sent
// anywhere. Storage can be blocked or full; the functions then say so instead of failing.
(() => {
    const key = "codelens-work";
    const solvedKey = "codelens-solved";

    function keep(name, value) {
        try {
            localStorage.setItem(name, JSON.stringify(value));
            return true;
        } catch {
            return false;
        }
    }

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
            return keep(key, work);
        },

        /** @returns {string[]} the ids of solved tasks. */
        loadSolved() {
            try {
                const ids = JSON.parse(localStorage.getItem(solvedKey));
                return Array.isArray(ids) ? ids.filter(id => typeof id === "string") : [];
            } catch {
                return [];
            }
        },

        /** @returns {boolean} whether they were kept. */
        saveSolved(ids) {
            return keep(solvedKey, ids);
        }
    };
})();

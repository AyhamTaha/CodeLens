// Page-wide keys for the execution controls. It only names the command; C# decides what happens.
const commands = [
    { key: "F9", ctrl: false, command: "previous" },
    { key: "F10", ctrl: false, command: "next" },
    { key: "Enter", ctrl: true, command: "toggle" }
];

export function listen(dotNetReference) {
    const onKeyDown = event => {
        const match = commands.find(c => c.key === event.key && c.ctrl === (event.ctrlKey || event.metaKey));
        if (!match || event.altKey || event.shiftKey) return;

        // Taken before the editor and the browser see it. Holding Ctrl+Enter must not flicker.
        event.preventDefault();
        event.stopPropagation();
        if (!(event.repeat && match.command === "toggle")) {
            dotNetReference.invokeMethodAsync("OnShortcut", match.command);
        }
    };

    document.addEventListener("keydown", onKeyDown, true);
    return { dispose: () => document.removeEventListener("keydown", onKeyDown, true) };
}

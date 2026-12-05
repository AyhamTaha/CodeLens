// Browser-side code editor for CodeLens. It only edits and decorates text:
// parsing and execution happen in C# (CodeLens.Core).
import { Compartment, EditorState, RangeSet, StateEffect, StateField } from "@codemirror/state";
import {
    Decoration, EditorView, GutterMarker, drawSelection, gutter, highlightSpecialChars,
    keymap, lineNumbers
} from "@codemirror/view";
import { defaultKeymap, history, historyKeymap, indentWithTab } from "@codemirror/commands";
import {
    HighlightStyle, StreamLanguage, bracketMatching, indentOnInput, indentUnit, syntaxHighlighting
} from "@codemirror/language";
import { tags } from "@lezer/highlight";

// Word lists mirror docs/JAVA_SPECIFICATION.md. Used for colouring only.
const types = new Set(["int", "double", "boolean", "char", "String", "Scanner"]);
const keywords = new Set([
    "if", "else", "for", "while", "do", "switch", "case", "default", "break", "continue", "true", "false",
    "new", "final", "public", "static", "class", "void", "return", "import"
]);
const builtins = new Set([
    "System", "println", "print", "nextInt", "nextDouble", "nextBoolean", "next", "nextLine", "close",
    "Math", "abs", "max", "min", "pow", "sqrt", "round", "length", "charAt", "equals", "equalsIgnoreCase",
    "substring", "indexOf", "toUpperCase", "toLowerCase"
]);

const codeLensLanguage = StreamLanguage.define({
    name: "codelens-java",
    startState: () => ({ inBlockComment: false }),
    token(stream, state) {
        if (state.inBlockComment) {
            if (stream.skipTo("*/")) {
                stream.pos += 2;
                state.inBlockComment = false;
            } else {
                stream.skipToEnd();
            }
            return "comment";
        }
        if (stream.eatSpace()) return null;
        if (stream.match("//")) {
            stream.skipToEnd();
            return "comment";
        }
        if (stream.match("/*")) {
            state.inBlockComment = true;
            return "comment";
        }
        if (stream.match(/^"(?:[^"\\]|\\.)*"?/)) return "string";
        if (stream.match(/^'(?:[^'\\]|\\.)*'?/)) return "string";
        if (stream.match(/^\d+(?:\.\d+)?(?:[eE][+-]?\d+)?/)) return "number";
        const word = stream.match(/^[A-Za-z_]\w*/);
        if (word) {
            if (types.has(word[0])) return "typeName";
            if (keywords.has(word[0])) return "keyword";
            if (builtins.has(word[0])) return "macroName";
            return "variableName";
        }
        stream.next();
        return null;
    },
    languageData: { commentTokens: { line: "//", block: { open: "/*", close: "*/" } } }
});

// Colours come from CSS variables so the page theme controls them.
const highlightStyle = HighlightStyle.define([
    { tag: tags.keyword, color: "var(--syntax-keyword)" },
    { tag: tags.typeName, color: "var(--syntax-type)" },
    { tag: tags.macroName, color: "var(--syntax-builtin)" },
    { tag: tags.string, color: "var(--syntax-string)" },
    { tag: tags.number, color: "var(--syntax-number)" },
    { tag: tags.comment, color: "var(--text-muted)", fontStyle: "italic" }
]);

const theme = EditorView.theme({
    "&": { color: "var(--text)", backgroundColor: "var(--surface)", fontSize: "0.95rem", flex: "1 1 auto", minHeight: "0" },
    "&.cm-focused": { outline: "2px solid var(--accent)", outlineOffset: "-2px" },
    ".cm-scroller": { fontFamily: "var(--font-code)", lineHeight: "1.7", overflow: "auto" },
    ".cm-content": { caretColor: "var(--text)" },
    ".cm-cursor": { borderLeftColor: "var(--text)" },
    ".cm-selectionBackground, &.cm-focused > .cm-scroller > .cm-selectionLayer .cm-selectionBackground": {
        backgroundColor: "var(--selection)"
    },
    ".cm-gutters": { backgroundColor: "var(--surface)", color: "var(--text-muted)", border: "none" },
    ".cm-marker-gutter": { width: "1.4em", textAlign: "center" },
    ".cm-line-current": { backgroundColor: "var(--lens-soft)", boxShadow: "inset 3px 0 0 var(--lens)" },
    ".cm-line-error": { backgroundColor: "var(--error-soft)", boxShadow: "inset 3px 0 0 var(--error)" },
    ".cm-marker-current": { color: "var(--lens)" },
    ".cm-marker-error": { color: "var(--error)", fontWeight: "700" }
});

class LineMarker extends GutterMarker {
    constructor(symbol, className, label) {
        super();
        this.symbol = symbol;
        this.className = className;
        this.label = label;
    }

    toDOM() {
        const element = document.createElement("span");
        element.className = this.className;
        element.textContent = this.symbol;
        element.title = this.label;
        return element;
    }
}

const currentMarker = new LineMarker("▶", "cm-marker-current", "Next line to run");
const errorMarker = new LineMarker("✕", "cm-marker-error", "Error on this line");
const currentLineDecoration = Decoration.line({ class: "cm-line-current" });
const errorLineDecoration = Decoration.line({ class: "cm-line-error" });

const setMarkedLines = StateEffect.define();

const markedLines = StateField.define({
    create: () => ({ current: null, error: null }),
    update(value, transaction) {
        // Line markers describe one exact version of the text, so editing clears them.
        let next = transaction.docChanged ? { current: null, error: null } : value;
        for (const effect of transaction.effects) {
            if (effect.is(setMarkedLines)) next = effect.value;
        }
        return next;
    }
});

function markedRanges(state, currentValue, errorValue) {
    const { current, error } = state.field(markedLines);
    return [[current, currentValue], [error, errorValue]]
        .filter(([line]) => Number.isInteger(line) && line >= 1 && line <= state.doc.lines)
        .sort((a, b) => a[0] - b[0])
        .map(([line, value]) => value.range(state.doc.line(line).from));
}

const lineDecorations = EditorView.decorations.compute([markedLines, "doc"], state =>
    Decoration.set(markedRanges(state, currentLineDecoration, errorLineDecoration), true));

const markerGutter = gutter({
    class: "cm-marker-gutter",
    markers: view => RangeSet.of(markedRanges(view.state, currentMarker, errorMarker), true),
    initialSpacer: () => currentMarker
});

// Scrolls the editor's own box only. CodeMirror's scrollIntoView would also move the page, taking
// a reader on a small screen away from the memory panel at every step.
function revealLine(view, line) {
    if (!Number.isInteger(line) || line < 1 || line > view.state.doc.lines) return;
    view.requestMeasure({
        // The page is measured later, and the text may have been replaced by a shorter one by then.
        read: () => line <= view.state.doc.lines ? view.lineBlockAt(view.state.doc.line(line).from) : null,
        write: block => {
            if (!block) return;
            const box = view.scrollDOM;
            if (block.top < box.scrollTop) {
                box.scrollTop = block.top;
            } else if (block.bottom > box.scrollTop + box.clientHeight) {
                box.scrollTop = block.bottom - box.clientHeight + view.documentPadding.top;
            }
        }
    });
}

export function createEditor(parent, options, dotNetReference) {
    const readOnly = new Compartment();
    let applyingExternalText = false;

    const view = new EditorView({
        parent,
        state: EditorState.create({
            doc: options.text,
            extensions: [
                markerGutter,
                lineNumbers(),
                highlightSpecialChars(),
                history(),
                drawSelection(),
                indentUnit.of("    "),
                EditorState.tabSize.of(4),
                indentOnInput(),
                bracketMatching(),
                codeLensLanguage,
                syntaxHighlighting(highlightStyle),
                keymap.of([...defaultKeymap, ...historyKeymap, indentWithTab]),
                markedLines,
                lineDecorations,
                theme,
                readOnly.of(EditorState.readOnly.of(options.readOnly)),
                EditorView.contentAttributes.of({ "aria-label": options.label }),
                EditorView.updateListener.of(update => {
                    if (update.docChanged && !applyingExternalText) {
                        dotNetReference.invokeMethodAsync("OnTextChanged", update.state.doc.toString());
                    }
                })
            ]
        })
    });

    return {
        setText(text) {
            applyingExternalText = true;
            try {
                view.dispatch({ changes: { from: 0, to: view.state.doc.length, insert: text } });
            } finally {
                applyingExternalText = false;
            }
        },
        setReadOnly(value) {
            view.dispatch({ effects: readOnly.reconfigure(EditorState.readOnly.of(value)) });
        },
        setMarkedLines(current, error) {
            view.dispatch({ effects: setMarkedLines.of({ current, error }) });
            revealLine(view, error ?? current);
        },
        destroy() {
            view.destroy();
        }
    };
}

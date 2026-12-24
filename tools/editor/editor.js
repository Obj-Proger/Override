// The code editor of the site: CodeMirror 6 with C# and PostgreSQL, colored like the rest of the code.
// Built into src/Override.Web/wwwroot/lib/editor/editor.js with `npm run build`; the site loads it on demand.

import { autocompletion, closeBrackets, closeBracketsKeymap, insertBracket } from "@codemirror/autocomplete";
import { cursorCharLeft, cursorCharRight, defaultKeymap, history, historyKeymap, indentWithTab } from "@codemirror/commands";
import { javascript } from "@codemirror/lang-javascript";
import { PostgreSQL, sql } from "@codemirror/lang-sql";
import {
    HighlightStyle,
    StreamLanguage,
    bracketMatching,
    indentOnInput,
    indentUnit,
    syntaxHighlighting,
} from "@codemirror/language";
import { clike } from "@codemirror/legacy-modes/mode/clike";
import { Compartment, EditorState } from "@codemirror/state";
import { EditorView, drawSelection, highlightActiveLine, keymap, lineNumbers } from "@codemirror/view";
import { tags } from "@lezer/highlight";

const words = (text) => Object.fromEntries(text.split(" ").map((word) => [word, true]));

// C# for the editor, colored the way Visual Studio does it as far as a tokenizer can tell: built-in types such as
// int and object are keywords, control flow keywords have their own color, a name before "(" is a method, a name
// declared after a type is a local. A capitalized name is a type only when it is one: declared in the code as a
// class, struct, record, interface or enum, a known .NET type, or standing where a type stands; capitalized
// properties and fields stay uncolored.
// The site's build uses Roslyn for exact colors; the editor has no compiler at hand.
const csharpBase = clike({
    name: "csharp",
    keywords: words(
        "abstract as base bool byte char checked class const decimal default delegate double enum event explicit " +
        "extern false fixed float implicit in int interface internal is lock long namespace new null object operator " +
        "out override params private protected public readonly record ref sbyte sealed short sizeof stackalloc static " +
        "string struct this true typeof uint ulong unchecked unsafe ushort using var virtual void volatile get set init " +
        "async nameof nint nuint"),
    builtin: words(
        "if else switch case do for foreach while break continue return goto throw try catch finally yield await"),
    types: words(
        "Action ArrayList Console Dictionary Exception Func HashSet IComparable IDisposable IEnumerable IEnumerator " +
        "IList List Math Nullable Queue Span Stack String StringBuilder Task TimeSpan DateTime Guid Array Enum Object " +
        "Int32 Int64 Boolean Char Double Decimal InvalidCastException InvalidOperationException ArgumentException " +
        "ArgumentNullException NotImplementedException NotSupportedException KeyValuePair Lazy ValueTask " +
        "Enumerable File Path Directory Convert Random Environment DateOnly TimeOnly DateTimeOffset Predicate " +
        "Comparison IComparer IEqualityComparer IReadOnlyList IReadOnlyCollection IReadOnlyDictionary ICollection " +
        "IDictionary ISet LinkedList SortedDictionary SortedSet PriorityQueue Memory ReadOnlySpan ReadOnlyMemory " +
        "EventHandler EventArgs Tuple ValueTuple ArgumentOutOfRangeException FormatException IndexOutOfRangeException " +
        "KeyNotFoundException NullReferenceException ObjectDisposedException OverflowException DivideByZeroException " +
        "IOException FileNotFoundException IAsyncDisposable IAsyncEnumerable CancellationToken StringComparison " +
        "StringComparer ArrayPool GC Interlocked Monitor Thread Volatile Regex Encoding Stream StreamReader " +
        "StreamWriter MemoryStream FileStream HttpClient JsonSerializer Attribute Type"),
    blockKeywords: words("catch class do else finally for foreach if struct switch try while record interface enum namespace"),
    defKeywords: words("var"),
    atoms: words("true false null"),
    hooks: {
        "@": (stream, state) => {
            if (stream.eat('"')) {
                state.tokenize = verbatimString;
                return verbatimString(stream, state);
            }

            stream.eatWhile(/[\w$_]/);
            return "meta";
        },
    },
});

function verbatimString(stream, state) {
    let next;
    while ((next = stream.next()) != null) {
        if (next === '"' && !stream.eat('"')) {
            state.tokenize = null;
            break;
        }
    }

    return "string";
}

// Built-in types: a name right after one of them is being declared.
const typeKeywords = new Set(
    "bool byte char decimal double float int long object sbyte short string uint ulong ushort var nint nuint dynamic"
        .split(" "));

// Punctuation that can stand between a type and the declared name: generic arguments, arrays, nullable.
const typePunctuation = /^[<>?\[\],]+$/;

const callFollows = /^\s*(<[\w\s,<>]*>)?\s*\(/;

// Words after which a name is not being declared: "x is Point" and "Count switch { ... }" are not declarations.
const notDeclared = /^(is|as|and|or|not|when|switch|with|in|on|equals|by|into|select|where|orderby|group|join|let)\b/;

// What follows a name that stands where a type stands: generic arguments ("List<int>"), the end of generic
// arguments ("Dictionary<string, Order>"), or a declared name after it, maybe nullable or an array ("Order? last").
function standsAsType(rest) {
    if (/^(<|>|,\s*[A-Z\w]|\[\])/.test(rest))
        return true;

    const declaration = /^\??(\[\])?\??\s+([A-Za-z_]\w*)/.exec(rest);
    return declaration !== null && !notDeclared.test(declaration[2]);
}

// The classes, structs, records, interfaces and enums declared in the code, wherever they are in it: with
// top-level statements the types are declared below the code that uses them.
const declarationPattern = /\b(?:class|struct|record|interface|enum)\s+(?:class\s+|struct\s+)?([A-Z]\w*)/g;

function declaredTypes(text) {
    return [...new Set([...text.matchAll(declarationPattern)].map((m) => m[1]))].sort();
}

// Locals and parameters are colored on every use, as in Visual Studio. The editor has no compiler, so it
// remembers lower-case names declared after a type ("long sum", "object item", "ArrayList numbers") and colors
// those names further on. Capitalized names declared after a type are fields and properties, which stay uncolored.
function csharpWith(declared) {
    const declaredSet = new Set(declared);

    return {
        ...csharpBase,
        startState(indentUnit) {
            const state = csharpBase.startState(indentUnit);
            state.locals = new Set();
            state.members = new Set();
            state.afterType = false;
            state.afterNew = false;
            return state;
        },
        copyState(state) {
            const copy = csharpBase.copyState ? csharpBase.copyState(state) : { ...state };
            copy.locals = new Set(state.locals);
            copy.members = new Set(state.members);
            return copy;
        },
        token(stream, state) {
            const style = csharpBase.token(stream, state);
            const text = stream.current();
            if (/^\s+$/.test(text))
                return style;

            const afterNew = state.afterNew;
            state.afterNew = style === "keyword" && text === "new";

            // "builtin" already has a meaning in CodeMirror's legacy token names, so control keywords are
            // returned under the name of their highlighting tag instead.
            if (style === "builtin") {
                state.afterType = false;
                return "controlKeyword";
            }

            if (style === "keyword") {
                state.afterType = typeKeywords.has(text);
                return style;
            }

            if (style === "type") {
                state.afterType = true;
                return style;
            }

            if (style === "variable" || style === "def") {
                const afterType = state.afterType;
                const isMember = stream.string.charAt(stream.start - 1) === ".";
                const rest = stream.string.slice(stream.pos);
                state.afterType = false;

                if (!isMember && /^[A-Z]/.test(text)) {
                    if (afterNew || declaredSet.has(text)
                        || (!state.members.has(text) && (standsAsType(rest) || /^\./.test(rest)))) {
                        state.afterType = true;
                        return "type";
                    }

                    if (stream.match(callFollows, false))
                        return "function";

                    if (afterType)
                        state.members.add(text);

                    return "variable";
                }

                if (stream.match(callFollows, false))
                    return "function";

            if (!isMember && /^[a-z_]/.test(text) && (afterType || state.locals.has(text))) {
                state.locals.add(text);
                return "local";
            }

            return "variable";
        }

            // Punctuation and operators end the type, except inside a type.
            if ((style == null || style === "operator") && typePunctuation.test(text))
                return style;

            state.afterType = false;
            return style;
        },
        // Own token names map to tags here. Legacy names such as "def" are mapped by CodeMirror itself,
        // and their tags did not reach the colors below.
        tokenTable: {
            function: tags.function(tags.variableName),
            local: tags.local(tags.variableName),
        },
    };
}

/** C# colored with the types declared in the text; reconfigured when the declared types change. */
function csharpLanguage(text) {
    return StreamLanguage.define(csharpWith(declaredTypes(text)));
}

// Colors come from the site's CSS variables, so the editor follows the light and dark theme.
const highlight = HighlightStyle.define([
    { tag: tags.controlKeyword, color: "var(--c-kw-ctrl)" },
    { tag: tags.keyword, color: "var(--c-kw)" },
    { tag: [tags.typeName, tags.className, tags.namespace], color: "var(--c-type)" },
    { tag: [tags.string, tags.character, tags.special(tags.string)], color: "var(--c-str)" },
    { tag: tags.number, color: "var(--c-num)" },
    { tag: [tags.comment, tags.lineComment, tags.blockComment], color: "var(--c-cmt)" },
    { tag: tags.function(tags.variableName), color: "var(--c-method)" },
    { tag: [tags.local(tags.variableName), tags.definition(tags.variableName)], color: "var(--c-local)" },
    { tag: [tags.meta, tags.processingInstruction], color: "var(--c-pre)" },
]);

const theme = EditorView.theme({
    "&": {
        color: "var(--code-text)",
        backgroundColor: "var(--code-bg)",
        border: "1px solid var(--border-strong)",
        borderRadius: "8px",
        fontSize: "14px",
    },
    "&.cm-focused": { outline: "2px solid var(--accent)", outlineOffset: "1px" },
    ".cm-scroller": { fontFamily: "var(--mono)", lineHeight: "1.6", minHeight: "120px" },
    ".cm-content": { caretColor: "var(--strong)", padding: "10px 0" },
    ".cm-gutters": { backgroundColor: "var(--code-bg)", color: "var(--muted)", border: "none" },
    ".cm-activeLine": { backgroundColor: "color-mix(in srgb, var(--accent) 6%, transparent)" },
    ".cm-activeLineGutter": { backgroundColor: "transparent", color: "var(--text)" },
    "&.cm-focused .cm-cursor": { borderLeftColor: "var(--strong)" },
    "&.cm-focused .cm-selectionBackground, .cm-selectionBackground": {
        backgroundColor: "color-mix(in srgb, var(--accent) 30%, transparent)",
    },
});

const editors = new Map();
let nextId = 1;

// Symbols that a phone keyboard hides on its second and third pages.
const keys = {
    csharp: ["tab", "←", "→", "{", "}", "(", ")", "[", "]", ";", "=", "<", ">", "\"", ".", ",", "!", "&", "|", "+", "-", "*", "/", ":", "?", "_", "'"],
    javascript: ["tab", "←", "→", "{", "}", "(", ")", "[", "]", ";", "=", "<", ">", "`", "\"", "'", ".", ",", "!", "&", "|", "+", "-", "*", "/", ":", "?", "$", "_"],
    typescript: ["tab", "←", "→", "{", "}", "(", ")", "[", "]", ";", "=", "<", ">", "`", "\"", "'", ".", ",", "!", "&", "|", "+", "-", "*", "/", ":", "?", "$", "_"],
    sql: ["tab", "←", "→", "(", ")", "*", ",", ";", "=", "<", ">", "'", ".", "\"", "%", "_", "+", "-", "/", ":"],
};

const brackets = new Set(["(", "[", "{", "\"", "'"]);

function press(view, key) {
    if (key === "←") {
        cursorCharLeft(view);
    } else if (key === "→") {
        cursorCharRight(view);
    } else if (brackets.has(key) && insertBracket(view.state, key)) {
        view.dispatch(insertBracket(view.state, key));
    } else {
        view.dispatch({ ...view.state.replaceSelection(key === "tab" ? "    " : key), scrollIntoView: true, userEvent: "input" });
    }
}

/**
 * A row of symbol keys over the phone keyboard. It shows while the editor has the focus and follows the visual
 * viewport, which shrinks when the keyboard opens. Taps do not take the focus, so the keyboard stays open.
 */
function createKeyBar(view, language) {
    const bar = document.createElement("div");
    bar.className = "code-keys";
    bar.setAttribute("role", "toolbar");
    bar.setAttribute("aria-label", "Символы");

    for (const key of keys[language] ?? keys.csharp) {
        const button = document.createElement("button");
        button.type = "button";
        button.textContent = key === "tab" ? "Tab" : key;
        button.setAttribute("aria-label", key === "tab" ? "Отступ (Tab)" : key === "←" ? "Влево" : key === "→" ? "Вправо" : key);
        button.addEventListener("pointerdown", (event) => event.preventDefault());
        button.addEventListener("click", () => {
            press(view, key);
            view.focus();
        });
        bar.append(button);
    }

    document.body.append(bar);

    const viewport = window.visualViewport;
    const place = () => {
        const covered = viewport ? window.innerHeight - viewport.height - viewport.offsetTop : 0;
        bar.style.bottom = `${Math.max(0, covered)}px`;
    };
    viewport?.addEventListener("resize", place);
    viewport?.addEventListener("scroll", place);

    return {
        show(visible) {
            bar.classList.toggle("is-visible", visible);
            if (visible) {
                place();
            }
        },
        remove() {
            viewport?.removeEventListener("resize", place);
            viewport?.removeEventListener("scroll", place);
            bar.remove();
        },
    };
}

/**
 * Keeps what is typed in local storage under draftKey, half a second after the last change, so that code survives
 * leaving the page or reloading it. The value is the tag, a line break and the text. Text equal to baseline,
 * the starter code, is not a draft and is removed.
 */
function draftSaver(draftKey, baseline, tag) {
    let timer = null;
    return EditorView.updateListener.of((update) => {
        if (!draftKey || !update.docChanged) return;
        clearTimeout(timer);
        timer = setTimeout(() => {
            const text = update.state.doc.toString();
            try {
                if (text === baseline) window.localStorage.removeItem(draftKey);
                else window.localStorage.setItem(draftKey, tag + "\n" + text);
            } catch (e) {
                // Storage is disabled or full: the editor works without drafts.
            }
        }, 500);
    });
}

/** Creates an editor inside host and returns its id for the other functions. */
export function create(host, text, language, draftKey, baseline, tag) {
    let bar = null;
    const syntax = new Compartment();
    let declared = declaredTypes(text).join(",");
    const view = new EditorView({
        parent: host,
        state: EditorState.create({
            doc: text,
            extensions: [
                lineNumbers(),
                history(),
                drawSelection(),
                highlightActiveLine(),
                indentOnInput(),
                bracketMatching(),
                closeBrackets(),
                autocompletion({ activateOnTyping: false }),
                indentUnit.of("    "),
                EditorState.tabSize.of(4),
                keymap.of([...closeBracketsKeymap, ...defaultKeymap, ...historyKeymap, indentWithTab]),
                syntax.of(language === "sql" ? sql({ dialect: PostgreSQL }) : language === "javascript" ? javascript() : language === "typescript" ? javascript({ typescript: true, jsx: true }) : csharpLanguage(text)),
                // A class declared or renamed while typing changes which names are types.
                EditorView.updateListener.of((update) => {
                    if (language !== "csharp" || !update.docChanged) return;
                    const doc = update.state.doc.toString();
                    const now = declaredTypes(doc).join(",");
                    if (now === declared) return;
                    declared = now;
                    queueMicrotask(() => update.view.dispatch({ effects: syntax.reconfigure(csharpLanguage(doc)) }));
                }),
                syntaxHighlighting(highlight),
                theme,
                // Long lines wrap so the editor never scrolls sideways on a phone.
                EditorView.lineWrapping,
                EditorView.contentAttributes.of({ "aria-label": "Редактор кода", spellcheck: "false" }),
                // The cursor line stays above the symbol keys when the editor scrolls to it.
                EditorView.scrollMargins.of(() => ({ bottom: bar ? 60 : 0 })),
                EditorView.domEventHandlers({
                    focus: () => bar?.show(true),
                    blur: () => bar?.show(false),
                }),
                draftSaver(draftKey, baseline, tag),
            ],
        }),
    });

    // Only touch screens get the keys: a real keyboard has all the symbols.
    if (window.matchMedia("(pointer: coarse)").matches) {
        bar = createKeyBar(view, language);
    }

    const id = nextId++;
    editors.set(id, { view, bar });
    return id;
}

export function getText(id) {
    return editors.get(id)?.view.state.doc.toString() ?? "";
}

export function setText(id, text) {
    const view = editors.get(id)?.view;
    view?.dispatch({ changes: { from: 0, to: view.state.doc.length, insert: text } });
}

export function dispose(id) {
    const editor = editors.get(id);
    editor?.bar?.remove();
    editor?.view.destroy();
    editors.delete(id);
}

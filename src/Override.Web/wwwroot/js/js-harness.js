// Runs a JavaScript task: the reader's code, then the task's tests, in one async function.
// The same file runs in the browser (inside a worker) and in the content builder, so a task behaves the same in both.
// Timers are virtual: setTimeout and Date.now follow a clock that moves only when the code waits, or when the tests
// call clock.tick, so tasks about debounce or retries finish at once and always the same way.
(function (global) {
    "use strict";

    class AssertionFailure extends Error {}

    function show(value, depth) {
        depth = depth || 0;
        if (depth > 4) return "…";
        if (typeof value === "string") return depth === 0 ? JSON.stringify(value) : JSON.stringify(value);
        if (typeof value === "bigint") return value + "n";
        if (typeof value === "function") return value.name ? "[Function " + value.name + "]" : "[Function]";
        if (typeof value === "symbol") return value.toString();
        if (value === null || typeof value !== "object") return Object.is(value, -0) ? "-0" : String(value);
        if (Array.isArray(value)) return "[" + value.map((item) => show(item, depth + 1)).join(", ") + "]";
        if (value instanceof Map) {
            return "Map {" + Array.from(value, ([k, v]) => show(k, depth + 1) + " => " + show(v, depth + 1)).join(", ") + "}";
        }
        if (value instanceof Set) return "Set {" + Array.from(value, (item) => show(item, depth + 1)).join(", ") + "}";
        if (value instanceof Date) return "Date(" + value.toISOString() + ")";
        if (value instanceof Error) return value.name + ": " + value.message;
        const name = value.constructor && value.constructor !== Object ? value.constructor.name + " " : "";
        const keys = Object.keys(value);
        return name + "{" + keys.map((key) => key + ": " + show(value[key], depth + 1)).join(", ") + "}";
    }

    function equal(a, b) {
        if (Object.is(a, b)) return true;
        if (typeof a !== "object" || typeof b !== "object" || a === null || b === null) return false;
        if (Object.getPrototypeOf(a) !== Object.getPrototypeOf(b)) return false;
        if (a instanceof Date) return a.getTime() === b.getTime();
        if (a instanceof Map) {
            if (a.size !== b.size) return false;
            for (const [key, value] of a) {
                if (!b.has(key) || !equal(value, b.get(key))) return false;
            }
            return true;
        }
        if (a instanceof Set) {
            if (a.size !== b.size) return false;
            for (const item of a) {
                if (!b.has(item)) return false;
            }
            return true;
        }
        if (Array.isArray(a)) {
            if (a.length !== b.length) return false;
            for (let i = 0; i < a.length; i++) {
                if (!equal(a[i], b[i])) return false;
            }
            return true;
        }
        const keys = Object.keys(a);
        if (keys.length !== Object.keys(b).length) return false;
        return keys.every((key) => Object.prototype.hasOwnProperty.call(b, key) && equal(a[key], b[key]));
    }

    function errorMatches(error, expected) {
        if (expected === undefined) return true;
        if (typeof expected === "function") return error instanceof expected;
        if (expected instanceof RegExp) return expected.test(String(error && error.message));
        return String(error && error.message) === String(expected);
    }

    function describe(expected) {
        if (typeof expected === "function") return expected.name;
        if (expected instanceof RegExp) return "с сообщением " + expected;
        return "с сообщением " + JSON.stringify(String(expected));
    }

    function throwsCheck(error, threw, expected) {
        if (!threw) throw new AssertionFailure("ожидалась ошибка" + (expected === undefined ? "" : " " + describe(expected)) + ", но её не было");
        if (!errorMatches(error, expected)) {
            throw new AssertionFailure("ожидалась ошибка " + describe(expected) + ", получено " + show(error));
        }
        return error;
    }

    const assert = {
        equal(actual, expected) {
            if (!equal(actual, expected)) throw new AssertionFailure("ожидалось " + show(expected) + ", получено " + show(actual));
        },
        notEqual(actual, expected) {
            if (equal(actual, expected)) throw new AssertionFailure("ожидалось значение, отличное от " + show(expected));
        },
        ok(value) {
            if (!value) throw new AssertionFailure("ожидалось истинное значение, получено " + show(value));
        },
        notOk(value) {
            if (value) throw new AssertionFailure("ожидалось ложное значение, получено " + show(value));
        },
        throws(action, expected) {
            let error;
            let threw = false;
            try {
                action();
            } catch (e) {
                error = e;
                threw = true;
            }
            return throwsCheck(error, threw, expected);
        },
        async rejects(action, expected) {
            let error;
            let threw = false;
            try {
                await (typeof action === "function" ? action() : action);
            } catch (e) {
                error = e;
                threw = true;
            }
            return throwsCheck(error, threw, expected);
        },
    };

    // A virtual clock: timers fire in time order, the same way every run.
    function createClock() {
        let now = 0;
        let nextId = 1;
        let timers = [];

        function add(callback, delay, args, repeat) {
            const id = nextId++;
            const ms = Math.max(0, Number(delay) || 0);
            timers.push({ id, at: now + ms, ms, callback, args, repeat, order: id });
            return id;
        }

        function clear(id) {
            timers = timers.filter((timer) => timer.id !== id);
        }

        function next() {
            let first = null;
            for (const timer of timers) {
                if (first === null || timer.at < first.at || (timer.at === first.at && timer.order < first.order)) first = timer;
            }
            return first;
        }

        function fire(timer) {
            now = Math.max(now, timer.at);
            if (timer.repeat) {
                timer.at = now + Math.max(1, timer.ms);
                timer.order = nextId++;
            } else {
                clear(timer.id);
            }
            if (typeof timer.callback === "function") timer.callback(...timer.args);
        }

        return {
            now: () => now,
            pending: () => timers.length,
            setTimeout: (callback, delay, ...args) => add(callback, delay, args, false),
            setInterval: (callback, delay, ...args) => add(callback, delay, args, true),
            clear,
            next,
            fire,
            // Moves the clock forward by ms, firing every timer that falls due on the way.
            tick(ms) {
                const target = now + Math.max(0, Number(ms) || 0);
                let fired = 0;
                for (let timer = next(); timer !== null && timer.at <= target; timer = next()) {
                    fire(timer);
                    if (++fired > 100000) throw new Error("Слишком много срабатываний таймеров");
                }
                now = target;
            },
        };
    }

    // Marks the start of each top-level statement of the tests, so a failed check can name its line.
    function instrument(tests) {
        const lines = tests.split("\n");
        const result = [];
        let open = true;
        for (let i = 0; i < lines.length; i++) {
            const line = lines[i];
            const trimmed = line.trim();
            const starts = open && trimmed !== "" && !/^\s/.test(line) && !/^[)\]}.,:?]/.test(trimmed) && !trimmed.startsWith("//");
            result.push(starts ? "__line(" + i + "); " + line : line);
            if (trimmed !== "" && !trimmed.startsWith("//")) open = /[;}]$/.test(trimmed);
        }
        return result.join("\n");
    }

    async function settle(promise, clock) {
        let done = false;
        let value;
        let error;
        let failed = false;
        promise.then(
            (v) => { done = true; value = v; },
            (e) => { done = true; failed = true; error = e; });

        for (let rounds = 0; ; rounds++) {
            // Let pending promise callbacks run before deciding that the code waits for a timer.
            for (let i = 0; i < 50 && !done; i++) await null;
            if (done) break;
            const timer = clock.next();
            if (timer === null) throw new Error("Код не завершился: он ждёт промис, который никогда не выполнится");
            if (rounds > 100000) throw new Error("Слишком много срабатываний таймеров");
            clock.fire(timer);
        }
        if (failed) throw error;
        return value;
    }

    // TypeScript is run as JavaScript once its types are removed (ts-strip.js); the types are not checked.
    function strip(code, tests, language) {
        if (language !== "typescript") return { code, tests };
        if (!global.overrideTs) throw new Error("TypeScript is not loaded.");
        return { code: global.overrideTs.strip(code), tests: global.overrideTs.strip(tests) };
    }

    // Returns { status: "passed" | "failed" | "error" | "compile", messages, output }.
    async function run(source, testSource, language) {
        let code, tests;
        try {
            ({ code, tests } = strip(source, testSource, language));
        } catch (error) {
            return { status: "compile", messages: [String(error && error.message ? error.message : error)], output: "" };
        }
        const output = [];
        const write = (...args) => output.push(args.map((arg) => (typeof arg === "string" ? arg : show(arg))).join(" "));
        const console = { log: write, info: write, warn: write, error: write, debug: write };
        const clock = createClock();
        const testLines = tests.split("\n");
        let current = -1;
        const __line = (index) => { current = index; };

        const realDate = global.Date;
        class VirtualDate extends realDate {
            constructor(...args) {
                if (args.length === 0) super(1767225600000 + clock.now());
                else super(...args);
            }
            static now() {
                return 1767225600000 + clock.now();
            }
        }

        const names = ["assert", "console", "clock", "setTimeout", "clearTimeout", "setInterval", "clearInterval", "Date", "__line"];
        const values = [assert, console, clock, clock.setTimeout, clock.clear, clock.setInterval, clock.clear, VirtualDate, __line];

        const AsyncFunction = Object.getPrototypeOf(async function () {}).constructor;
        let body;
        try {
            // The reader's code alone first: a syntax error there is reported as the reader's, not the tests'.
            new AsyncFunction(...names, code);
            body = new AsyncFunction(...names, code + "\n;\n" + instrument(tests));
        } catch (error) {
            return { status: "compile", messages: [String(error && error.message ? error.name + ": " + error.message : error)], output: output.join("\n") };
        }

        const where = () => (current >= 0 ? "Проверка " + testLines[current].trim().replace(/;$/, "") + ": " : "");
        try {
            await settle(body(...values), clock);
            return { status: "passed", messages: [], output: output.join("\n") };
        } catch (error) {
            if (error instanceof AssertionFailure) {
                return { status: "failed", messages: [where() + error.message], output: output.join("\n") };
            }
            const text = error instanceof Error ? error.name + ": " + error.message : "throw " + show(error);
            return { status: "error", messages: [where() + text], output: output.join("\n") };
        }
    }

    global.overrideJs = { run };
})(typeof globalThis !== "undefined" ? globalThis : this);

// Runs a JavaScript task in a worker, so a never-ending loop cannot freeze the page: after the time limit the worker
// is stopped. Each run gets a new worker, so nothing is left over from the previous one.
const limitMs = 3000;

export function run(code, tests, language) {
    return new Promise((resolve) => {
        let worker;
        try {
            worker = new Worker(new URL("./js-worker.js", import.meta.url));
        } catch (error) {
            resolve({ status: "error", messages: ["Не удалось запустить код: " + error.message], output: "" });
            return;
        }

        const timer = setTimeout(() => {
            worker.terminate();
            resolve({ status: "stopped", messages: ["Код выполнялся дольше " + limitMs / 1000 + " с: возможно, бесконечный цикл."], output: "" });
        }, limitMs);

        worker.onmessage = (event) => {
            clearTimeout(timer);
            worker.terminate();
            resolve(event.data);
        };
        worker.onerror = (event) => {
            clearTimeout(timer);
            worker.terminate();
            event.preventDefault();
            resolve({ status: "error", messages: [event.message || "Ошибка выполнения"], output: "" });
        };
        worker.postMessage({ code, tests, language });
    });
}

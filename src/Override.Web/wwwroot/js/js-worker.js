// A worker for one run of a JavaScript task: a fresh global scope each time, and the page can stop it at any moment.
importScripts("js-harness.js");

self.onmessage = async (event) => {
    const { code, tests, language } = event.data;
    if (language === "typescript" && !self.overrideTs) importScripts("ts-strip.js");
    const result = await self.overrideJs.run(code, tests, language);
    self.postMessage(result);
};

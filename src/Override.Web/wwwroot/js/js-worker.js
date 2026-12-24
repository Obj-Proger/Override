// A worker for one run of a JavaScript task: a fresh global scope each time, and the page can stop it at any moment.
importScripts("js-harness.js");

self.onmessage = async (event) => {
    const { code, tests } = event.data;
    const result = await self.overrideJs.run(code, tests);
    self.postMessage(result);
};

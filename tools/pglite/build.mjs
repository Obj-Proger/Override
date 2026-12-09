// Builds sql.js for the browser.
// PGlite reaches Node modules only when it runs under Node. Its `require("fs")` and `require("path")` would
// become static imports in an ES module, and the browser cannot load those, so they resolve to an empty module.
// The other Node modules are loaded with import() and stay external: that code never runs in the browser.

import { build } from "esbuild";

const nodeOnly = {
    name: "node-only",
    setup(b) {
        b.onResolve({ filter: /^(fs|path)$/ }, (args) => ({ path: args.path, namespace: "node-only" }));
        b.onLoad({ filter: /.*/, namespace: "node-only" }, () => ({ contents: "module.exports = {};", loader: "js" }));
    },
};

await build({
    entryPoints: ["sql.js"],
    bundle: true,
    format: "esm",
    minify: true,
    legalComments: "eof",
    target: "es2022",
    platform: "browser",
    external: ["node:*", "fs/promises", "url", "module", "crypto", "child_process", "worker_threads", "zlib", "stream"],
    plugins: [nodeOnly],
    outfile: "../../src/Override.Web/wwwroot/lib/pglite/sql.js",
});

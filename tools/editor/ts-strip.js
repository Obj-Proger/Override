// Turns TypeScript (and JSX) into plain JavaScript by removing the types, so the site's JavaScript harness can run
// TypeScript tasks. Line numbers stay the same, which keeps the harness's failure messages pointing at the right line.
import { transform } from "sucrase";

globalThis.overrideTs = {
    strip(code) {
        return transform(code, { transforms: ["typescript", "jsx"], disableESTransforms: true, production: true }).code;
    },
};

// Tells whether the site was updated after this page was opened. The script of the Blazor runtime has a
// fingerprint in its name that changes with every build, so a different name in a fresh copy of the start
// page means a new version. Files of the old version are gone by then, and lazy loads from this page fail.
window.overrideVersion = {
    isOutdated: async function () {
        const script = (doc) => doc.querySelector('script[src*="blazor.webassembly"]');
        const current = script(document);
        if (!current)
            return false;
        try {
            const response = await fetch(document.baseURI, { cache: "no-store" });
            if (!response.ok)
                return false;
            const latest = script(new DOMParser().parseFromString(await response.text(), "text/html"));
            return latest !== null && latest.getAttribute("src") !== current.getAttribute("src");
        } catch (e) {
            return false;
        }
    }
};

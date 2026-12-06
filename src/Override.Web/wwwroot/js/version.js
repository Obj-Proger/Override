// Finds out whether the site was updated since this page was loaded: the script tag of the Blazor loader carries a
// fingerprint of the build, so a fresh index.html with another fingerprint means a new version.
window.overrideVersion = {
    isOutdated: async function () {
        const script = (doc) => doc.querySelector('script[src*="blazor.webassembly"]');
        const current = script(document);
        if (!current) return false;
        try {
            const response = await fetch(document.baseURI, { cache: "no-store" });
            if (!response.ok) return false;
            const latest = script(new DOMParser().parseFromString(await response.text(), "text/html"));
            return latest !== null && latest.getAttribute("src") !== current.getAttribute("src");
        } catch (e) {
            return false;
        }
    },

    // Checks when the page comes back to the screen, as when a phone is unlocked, and every half an hour while it is
    // open, but not more often than every ten minutes. Tells the layout once, when a new version is found.
    watch: function (layout) {
        let last = 0;
        let found = false;
        const check = async () => {
            if (found || document.visibilityState !== "visible" || Date.now() - last < 10 * 60 * 1000) return;
            last = Date.now();
            if (await window.overrideVersion.isOutdated()) {
                found = true;
                layout.invokeMethodAsync("OnNewVersion");
            }
        };
        document.addEventListener("visibilitychange", check);
        setInterval(check, 30 * 60 * 1000);
    }
};

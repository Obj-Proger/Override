// Carries progress between devices in a link. The data is in the part of the address after #, which browsers
// never send to a server: it goes only from one browser to another through the person.
window.overrideTransfer = {
    // Reads links of the first form, compressed JSON. New links use a binary form read in .NET.
    unpack: async function (code) {
        const padded = code.replace(/-/g, '+').replace(/_/g, '/') + '='.repeat((4 - code.length % 4) % 4);
        const binary = atob(padded);
        const bytes = Uint8Array.from(binary, function (c) { return c.charCodeAt(0); });
        const stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream('deflate-raw'));
        return await new Response(stream).text();
    },

    // What follows # in an opened link ("p=..." or the older "import=..."), removed from the address so that a
    // reload does not offer it again.
    takeFromAddress: function () {
        const match = location.hash.match(/^#((?:p|import)=.+)$/);
        if (!match) {
            return null;
        }
        history.replaceState(null, '', location.pathname + location.search);
        return match[1];
    },

    canShare: function () {
        return typeof navigator.share === 'function';
    },

    share: async function (url) {
        try {
            await navigator.share({ title: 'Прогресс Override', url: url });
            return true;
        } catch {
            return false;
        }
    }
};

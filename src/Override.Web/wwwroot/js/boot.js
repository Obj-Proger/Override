// Starts Blazor and downloads its files with retries. On a phone the connection may drop for a moment, and a broken
// copy in the browser cache fails the integrity check: either would otherwise stop the site from starting. A retry
// waits a little and asks the server again, past the cache.
(function () {
    const delays = [500, 1500, 4000];

    function wait(ms) {
        return new Promise(function (resolve) { setTimeout(resolve, ms); });
    }

    async function fetchWithRetries(uri, integrity) {
        for (let attempt = 0; ; attempt++) {
            try {
                const response = await fetch(uri, {
                    cache: attempt === 0 ? 'no-cache' : 'reload',
                    integrity: integrity || undefined
                });
                if (response.ok || attempt >= delays.length) {
                    return response;
                }
            } catch (error) {
                if (attempt >= delays.length) {
                    throw error;
                }
            }
            await wait(delays[attempt]);
        }
    }

    function showFailure(error) {
        console.error(error);
        const panel = document.getElementById('blazor-error-ui');
        if (panel) {
            panel.style.display = 'block';
        }
    }

    // A standalone WebAssembly app takes the loader at the top level of the options.
    Blazor.start({
        loadBootResource: function (type, name, defaultUri, integrity) {
            // JavaScript modules must be given as addresses, not responses: the default loading is kept for them.
            if (type === 'dotnetjs' || type.indexOf('js-module') === 0) {
                return null;
            }
            return fetchWithRetries(defaultUri, integrity);
        }
    }).catch(showFailure);
})();

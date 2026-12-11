// Pages with a [data-ajax-region] element (for example Manage Users) load their choices, searches and
// actions without a full page reload. Links and forms marked with data-ajax are fetched in the
// background, and only that region (matched by its id) and the status messages are swapped.
(function () {
    const app = document.querySelector("[data-ajax-region]");
    const alerts = document.getElementById("page-alerts");
    if (!app || !app.id) return;

    async function load(url, options, pushHistory, scrollTarget) {
        app.setAttribute("aria-busy", "true");
        app.classList.add("is-loading");
        try {
            const response = await fetch(url, Object.assign({ headers: { "X-Requested-With": "fetch" } }, options));
            const html = await response.text();
            const doc = new DOMParser().parseFromString(html, "text/html");
            const nextApp = doc.getElementById(app.id);
            if (!response.ok || !nextApp) {
                // Session expired or unexpected page (e.g. redirected to login): fall back to normal navigation.
                window.location.href = response.url || url;
                return;
            }
            app.innerHTML = nextApp.innerHTML;
            // Replay the fade-in so the new content appears smoothly
            app.classList.remove("region-enter");
            void app.offsetWidth;
            app.classList.add("region-enter");
            const nextAlerts = doc.getElementById("page-alerts");
            if (alerts) alerts.innerHTML = nextAlerts ? nextAlerts.innerHTML : "";
            if (pushHistory && response.url) {
                history.pushState({ ajaxRegion: app.id }, "", response.url);
            }
            const targetEl = scrollTarget ? document.querySelector(scrollTarget) : null;
            if (targetEl) {
                targetEl.scrollIntoView({ behavior: "smooth", block: "start" });
            } else if (alerts && alerts.children.length > 0) {
                alerts.scrollIntoView({ behavior: "smooth", block: "nearest" });
            }
        } catch (err) {
            if (alerts) {
                alerts.innerHTML = '<div class="alert alert-danger">Could not reach the server. Check your connection and try again.</div>';
            }
        } finally {
            app.removeAttribute("aria-busy");
            app.classList.remove("is-loading");
        }
    }

    app.addEventListener("click", function (e) {
        const link = e.target.closest("a[data-ajax]");
        if (!link || e.ctrlKey || e.metaKey || e.shiftKey) return;
        e.preventDefault();
        load(link.href, { method: "GET" }, true, link.getAttribute("data-scroll-to"));
    });

    app.addEventListener("submit", function (e) {
        const form = e.target.closest("form[data-ajax]");
        if (!form) return;
        e.preventDefault();
        const method = (form.getAttribute("method") || "get").toUpperCase();
        const data = new FormData(form);
        const scrollTarget = form.getAttribute("data-scroll-to");
        if (method === "GET") {
            const url = new URL(form.action, window.location.href);
            url.search = new URLSearchParams(data).toString();
            load(url.toString(), { method: "GET" }, true, scrollTarget);
        } else {
            load(form.action, { method: "POST", body: data }, true, scrollTarget);
        }
    });

    window.addEventListener("popstate", function () {
        load(window.location.href, { method: "GET" }, false);
    });
})();

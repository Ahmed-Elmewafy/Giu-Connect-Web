// Light and dark mode switch. The theme chosen here is remembered in this browser.
(function () {
    var toggle = document.getElementById("themeToggle");
    if (!toggle) return;

    function current() {
        return document.documentElement.getAttribute("data-bs-theme") === "dark" ? "dark" : "light";
    }

    function updateButton() {
        var dark = current() === "dark";
        var label = dark ? "Switch to light mode" : "Switch to dark mode";
        toggle.setAttribute("aria-pressed", dark ? "true" : "false");
        toggle.setAttribute("aria-label", label);
        toggle.setAttribute("title", label);
    }

    toggle.addEventListener("click", function () {
        var next = current() === "dark" ? "light" : "dark";
        document.documentElement.setAttribute("data-bs-theme", next);
        try { localStorage.setItem("giu-theme", next); } catch (e) { /* storage blocked: theme lasts for this page only */ }
        updateButton();
    });

    updateButton();
})();

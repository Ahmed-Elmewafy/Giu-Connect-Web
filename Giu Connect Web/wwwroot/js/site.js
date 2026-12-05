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

// Confirmation before any change is saved. Every form that posts data (adds, updates, deletes) opens
// a dialog first; the form is only sent after the user presses Confirm. Forms can set their own
// question with data-confirm="...", and forms that change nothing (log in) opt out with data-no-confirm.
(function () {
    var modalEl = document.getElementById("confirmModal");
    if (!modalEl || !window.bootstrap) return;

    var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    var messageEl = document.getElementById("confirmMessage");
    var okButton = document.getElementById("confirmOk");
    var pending = null;

    function buttonText(form, submitter) {
        var button = submitter || form.querySelector('button[type="submit"], button:not([type]), input[type="submit"]');
        if (!button) return "";
        return (button.value && button.tagName === "INPUT" ? button.value : button.textContent).trim();
    }

    function isDanger(form, submitter) {
        var button = submitter || form.querySelector('button[type="submit"], button:not([type])');
        return !!button && /btn-(outline-)?danger/.test(button.className);
    }

    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement)) return;
        if ((form.getAttribute("method") || "get").toLowerCase() !== "post") return;
        if (form.hasAttribute("data-no-confirm")) return;
        if (form.dataset.confirmed === "1") {
            delete form.dataset.confirmed;
            return;
        }

        // Stop this submit (including the background loader) until the user answers.
        e.preventDefault();
        e.stopImmediatePropagation();

        var text = buttonText(form, e.submitter);
        messageEl.textContent = form.dataset.confirm ||
            (text ? 'Do you want to "' + text + '"? This change will be saved.' : "Do you want to save this change?");
        okButton.textContent = text || "Confirm";
        okButton.className = "btn btn-compact " + (isDanger(form, e.submitter) ? "btn-danger" : "btn-primary");
        pending = { form: form, submitter: e.submitter || null };
        modal.show();
    }, true);

    okButton.addEventListener("click", function () {
        var p = pending;
        pending = null;
        modal.hide();
        if (!p) return;
        p.form.dataset.confirmed = "1";
        if (p.form.requestSubmit) {
            p.form.requestSubmit(p.submitter && p.submitter.form === p.form ? p.submitter : undefined);
        } else {
            p.form.submit();
        }
    });

    modalEl.addEventListener("shown.bs.modal", function () { okButton.focus(); });
    modalEl.addEventListener("hidden.bs.modal", function () { pending = null; });
})();

// Filter forms marked data-auto-submit update their results as soon as a choice changes.
// Text boxes wait for Enter or the Apply button, so typing is not interrupted.
document.addEventListener("change", function (e) {
    var field = e.target;
    if (!(field instanceof HTMLSelectElement || (field instanceof HTMLInputElement && field.type === "checkbox"))) return;
    var form = field.closest("form[data-auto-submit]");
    if (!form) return;
    if (form.requestSubmit) form.requestSubmit(); else form.submit();
});

// When an action panel opens, ensure it is visible without forcing the user to scroll manually.
document.addEventListener("shown.bs.collapse", function (e) {
    var panel = e.target;
    if (!panel || !panel.classList || !panel.classList.contains("action-panel")) return;
    var rect = panel.getBoundingClientRect();
    if (rect.top < 0 || rect.bottom > window.innerHeight) {
        panel.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }
});

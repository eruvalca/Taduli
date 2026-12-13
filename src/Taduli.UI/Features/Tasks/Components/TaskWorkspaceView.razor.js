export function focusSearch() {
    const selectors = [
        "#workspace-search-query",
        ".desktop-workspace-search fluent-text-input"
    ];

    for (const selector of selectors) {
        const control = document.querySelector(selector);
        if (!(control instanceof HTMLElement) || !isVisible(control)) {
            continue;
        }

        const input = control.shadowRoot?.querySelector("input");
        if (input && isVisible(input)) {
            input.focus();
            return;
        }
    }
}

function isVisible(element) {
    const style = getComputedStyle(element);
    return element.isConnected
        && style.display !== "none"
        && style.visibility !== "hidden"
        && element.getClientRects().length > 0;
}

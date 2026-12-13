export function getQuery() {
    const control = document.querySelector(
        ".desktop-workspace-search fluent-text-input"
    );
    return control?.shadowRoot?.querySelector("input")?.value ?? "";
}

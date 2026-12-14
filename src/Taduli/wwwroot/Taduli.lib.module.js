export function afterWebStarted(blazor) {
    blazor.addEventListener("enhancedload", () => {
        globalThis.TaduliTheme?.reapply();
    });
}

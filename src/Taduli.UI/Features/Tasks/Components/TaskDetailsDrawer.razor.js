const states = new WeakMap();
let lastExternalFocus = null;

function isVisible(element) {
    const style = getComputedStyle(element);
    return style.display !== "none"
        && style.visibility !== "hidden"
        && element.getClientRects().length > 0;
}

function getFocusables(element) {
    const selector = [
        "a[href]",
        "button:not([disabled])",
        "input:not([disabled])",
        "select:not([disabled])",
        "textarea:not([disabled])",
        "[tabindex]:not([tabindex='-1'])",
        "fluent-button:not([disabled])",
        "fluent-checkbox:not([disabled])",
        "fluent-select:not([disabled])",
        "fluent-text-input:not([disabled])",
        "fluent-text-area:not([disabled])"
    ].join(",");

    const elements = [];
    for (const candidate of element.querySelectorAll(selector)) {
        if (isVisible(candidate)) {
            elements.push(candidate);
        }
    }

    return elements;
}

function focusElement(element) {
    if (!element?.isConnected) {
        return;
    }

    element.focus();
    if (element.shadowRoot) {
        const internalTarget = element.shadowRoot.querySelector(
            "button:not([disabled]), input:not([disabled]), textarea:not([disabled])"
        );
        internalTarget?.focus();
    }
}

export function initialize(element) {
    if (states.has(element)) {
        return;
    }

    const activeElement = document.activeElement;
    const opener = activeElement instanceof HTMLElement
        && activeElement !== document.body
        && !element.contains(activeElement)
            ? activeElement
            : lastExternalFocus;
    const mediaQuery = matchMedia("(max-width: 40rem)");
    const updateModalState = () => {
        element.setAttribute("aria-modal", mediaQuery.matches ? "true" : "false");
        requestAnimationFrame(() => {
            const activeElement = document.activeElement;
            if (element.contains(activeElement) && !isVisible(activeElement)) {
                const first = getFocusables(element)[0];
                if (first) {
                    focusElement(first);
                }
            }
        });
    };
    const onKeyDown = event => {
        if (event.key !== "Tab" || !mediaQuery.matches) {
            return;
        }

        const focusables = getFocusables(element);
        if (focusables.length === 0) {
            event.preventDefault();
            element.focus();
            return;
        }

        const first = focusables[0];
        const last = focusables[focusables.length - 1];
        const activePath = event.composedPath();
        if (!activePath.includes(element)) {
            event.preventDefault();
            focusElement(event.shiftKey ? last : first);
        } else if (event.shiftKey && activePath.includes(first)) {
            event.preventDefault();
            focusElement(last);
        } else if (!event.shiftKey && activePath.includes(last)) {
            event.preventDefault();
            focusElement(first);
        }
    };
    const onFocusIn = event => {
        if (element.contains(event.target)) {
            return;
        }

        if (event.target instanceof HTMLElement
            && event.target !== document.body) {
            if (mediaQuery.matches) {
                const target = getFocusables(element)[0];
                if (target) {
                    focusElement(target);
                }

                return;
            }

            lastExternalFocus = event.target;
        }
    };

    document.addEventListener("keydown", onKeyDown, true);
    document.addEventListener("focusin", onFocusIn, true);
    mediaQuery.addEventListener("change", updateModalState);
    states.set(element, { mediaQuery, onFocusIn, onKeyDown, opener, updateModalState });
    lastExternalFocus = opener instanceof HTMLElement ? opener : null;
    updateModalState();

    const initialTarget = getFocusables(element)[0];
    if (initialTarget) {
        focusElement(initialTarget);
    }
}

export function dispose(element) {
    const state = states.get(element);
    if (!state) {
        return;
    }

    document.removeEventListener("keydown", state.onKeyDown, true);
    document.removeEventListener("focusin", state.onFocusIn, true);
    state.mediaQuery.removeEventListener("change", state.updateModalState);
    states.delete(element);
    requestAnimationFrame(() => {
        if (document.querySelector(".task-details-drawer")) {
            return;
        }

        const opener = lastExternalFocus ?? state.opener;
        if (opener instanceof HTMLElement && opener.isConnected) {
            focusElement(opener);
            return;
        }

        const fallback = document.querySelector(
            "[data-task-details-focus-fallback]"
        );
        if (fallback instanceof HTMLElement) {
            focusElement(fallback);
        }
    });
}

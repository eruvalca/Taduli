const states = new WeakMap();
const escapeHandlers = new WeakMap();
const modalStateChangeEvent = "taduli:modal-state-change";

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
        "fluent-button:not([disabled])"
    ].join(",");

    return [...element.querySelectorAll(selector)].filter(isVisible);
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

function notifyModalStateChange() {
    document.dispatchEvent(new Event(modalStateChangeEvent));
}

export function initialize(root) {
    if (!root?.isConnected || escapeHandlers.has(root)) {
        return;
    }

    const onKeyDown = event => {
        if (!root.isConnected || event.key !== "Escape") {
            return;
        }

        const panel = root.querySelector(".account-menu-panel");
        const backdrop = root.querySelector(".account-menu-backdrop");
        if (!panel
            || !backdrop
            || event.composedPath().includes(panel)) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        backdrop.click();
    };

    escapeHandlers.set(root, onKeyDown);
    document.addEventListener("keydown", onKeyDown, true);
}

function deactivate(root, restoreFocus) {
    const state = states.get(root);
    if (!state) {
        return;
    }

    document.removeEventListener("keydown", state.onKeyDown, true);
    document.removeEventListener("focusin", state.onFocusIn, true);
    state.mediaQuery.removeEventListener("change", state.updateModalState);
    state.layoutItem?.classList.remove("account-menu-layout-active");
    document.documentElement.classList.remove("account-menu-open");
    notifyModalStateChange();
    states.delete(root);

    if (restoreFocus && state.trigger.isConnected) {
        requestAnimationFrame(() => focusElement(state.trigger));
    }
}

export function sync(root, isOpen, restoreFocus) {
    if (!root?.isConnected) {
        return;
    }

    if (!isOpen) {
        deactivate(root, restoreFocus);
        return;
    }

    if (states.has(root)) {
        return;
    }

    const panel = root.querySelector(".account-menu-panel");
    const trigger = root.querySelector(".account-menu-trigger");
    const backdrop = root.querySelector(".account-menu-backdrop");
    const layoutItem = root.closest(".fluent-layout-item");
    if (!panel || !trigger || !backdrop) {
        return;
    }

    const mediaQuery = matchMedia("(max-width: 40rem)");
    const updateModalState = () => {
        const wasModal = panel.getAttribute("aria-modal") === "true";
        const isModal = mediaQuery.matches;
        panel.setAttribute("aria-modal", isModal ? "true" : "false");
        layoutItem?.classList.toggle("account-menu-layout-active", isModal);
        document.documentElement.classList.toggle("account-menu-open", isModal);
        notifyModalStateChange();

        requestAnimationFrame(() => {
            if (!panel.isConnected) {
                return;
            }

            const activeElement = document.activeElement;
            if ((isModal && !panel.contains(activeElement))
                || (wasModal && !isModal)
                || (panel.contains(activeElement) && !isVisible(activeElement))) {
                const target = getFocusables(panel)[0];
                if (target) {
                    focusElement(target);
                }
            }
        });
    };
    const onKeyDown = event => {
        if (event.key !== "Tab" || !mediaQuery.matches) {
            return;
        }

        const focusables = getFocusables(panel);
        if (focusables.length === 0) {
            event.preventDefault();
            panel.focus();
            return;
        }

        const first = focusables[0];
        const last = focusables[focusables.length - 1];
        const activePath = event.composedPath();
        if (!activePath.includes(panel)) {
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
        if (!mediaQuery.matches
            || !panel.isConnected
            || panel.contains(event.target)) {
            return;
        }

        const target = getFocusables(panel)[0];
        if (target) {
            focusElement(target);
        }
    };

    states.set(root, {
        mediaQuery,
        layoutItem,
        onFocusIn,
        onKeyDown,
        trigger,
        updateModalState
    });
    document.addEventListener("keydown", onKeyDown, true);
    document.addEventListener("focusin", onFocusIn, true);
    mediaQuery.addEventListener("change", updateModalState);
    updateModalState();

    const initialTarget = getFocusables(panel)[0];
    if (initialTarget) {
        requestAnimationFrame(() => focusElement(initialTarget));
    }
}

export function dispose(root) {
    deactivate(root, false);
    const onKeyDown = escapeHandlers.get(root);
    if (onKeyDown) {
        document.removeEventListener("keydown", onKeyDown, true);
        escapeHandlers.delete(root);
    }
}

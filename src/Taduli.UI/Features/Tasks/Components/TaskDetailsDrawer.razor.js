const states = new WeakMap();
const modalStateChangeEvent = "taduli:modal-state-change";
let activeState = null;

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

function isAccountMenuModalActive() {
    return document.documentElement.classList.contains("account-menu-open");
}

export function initialize(element) {
    if (!element.isConnected || states.has(element)) {
        return;
    }

    const previousState = activeState;
    if (previousState) {
        deactivate(previousState);
    }

    const activeElement = document.activeElement;
    const opener = activeElement instanceof HTMLElement
        && activeElement !== document.body
        && !element.contains(activeElement)
            ? activeElement
            : previousState?.opener;
    const mediaQuery = matchMedia("(max-width: 40rem)");
    let wasAccountMenuModalActive = false;
    const isActiveModal = () =>
        mediaQuery.matches && !isAccountMenuModalActive();
    const updateModalState = () => {
        const accountMenuModalActive = isAccountMenuModalActive();
        if (accountMenuModalActive && !wasAccountMenuModalActive) {
            const accountMenuTrigger = document.querySelector(
                "#account-menu-trigger"
            );
            if (accountMenuTrigger instanceof HTMLElement
                && accountMenuTrigger.isConnected) {
                state.opener = accountMenuTrigger;
            }
        }

        wasAccountMenuModalActive = accountMenuModalActive;
        const isModal = isActiveModal();
        element.setAttribute("aria-modal", isModal ? "true" : "false");
        requestAnimationFrame(() => {
            if (!element.isConnected || !isActiveModal()) {
                return;
            }

            const activeElement = document.activeElement;
            if ((isModal && !element.contains(activeElement))
                || (element.contains(activeElement) && !isVisible(activeElement))) {
                const first = getFocusables(element)[0];
                if (first) {
                    focusElement(first);
                }
            }
        });
    };
    const onKeyDown = event => {
        if (event.key !== "Tab" || !isActiveModal()) {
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
        if (element.contains(event.target)
            || isAccountMenuModalActive()) {
            return;
        }

        if (event.target instanceof HTMLElement
            && event.target !== document.body) {
            if (isActiveModal()) {
                const target = getFocusables(element)[0];
                if (target) {
                    focusElement(target);
                }

                return;
            }

            state.opener = event.target;
        }
    };

    const state = {
        element,
        mediaQuery,
        onFocusIn,
        onKeyDown,
        opener,
        updateModalState
    };
    document.addEventListener("keydown", onKeyDown, true);
    document.addEventListener("focusin", onFocusIn, true);
    document.addEventListener(modalStateChangeEvent, updateModalState);
    mediaQuery.addEventListener("change", updateModalState);
    states.set(element, state);
    activeState = state;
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

    deactivate(state);
    states.delete(element);
    requestAnimationFrame(() => {
        if (activeState || document.querySelector(".task-details-drawer")) {
            return;
        }

        restoreFocus(state.opener);
    });
}

export function focusCompletion(element) {
    if (!element.isConnected) {
        return;
    }

    const action = element.querySelector(".task-complete-button");
    if (action) {
        focusElement(action);
    }
}

function deactivate(state) {
    document.removeEventListener("keydown", state.onKeyDown, true);
    document.removeEventListener("focusin", state.onFocusIn, true);
    document.removeEventListener(modalStateChangeEvent, state.updateModalState);
    state.mediaQuery.removeEventListener("change", state.updateModalState);
    if (activeState === state) {
        activeState = null;
    }
}

function restoreFocus(opener) {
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
}

const states = new WeakMap();

function isVisible(element) {
    const style = getComputedStyle(element);
    return style.display !== "none"
        && style.visibility !== "hidden"
        && element.getClientRects().length > 0;
}

function getFocusables(sheet) {
    const selector = [
        "a[href]",
        "button:not([disabled])",
        "input:not([disabled])",
        "select:not([disabled])",
        "textarea:not([disabled])",
        "[tabindex]:not([tabindex='-1'])",
        "fluent-button:not([disabled])"
    ].join(",");

    return [...sheet.querySelectorAll(selector)].filter(isVisible);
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

function deactivate(root, restoreFocus) {
    const state = states.get(root);
    if (!state) {
        return;
    }

    document.removeEventListener("keydown", state.onKeyDown, true);
    document.removeEventListener("focusin", state.onFocusIn, true);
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

    const sheet = root.querySelector(".list-options-sheet");
    const trigger = root.querySelector(".mobile-list-options-trigger");
    if (!sheet || !trigger) {
        return;
    }

    const mediaQuery = matchMedia("(max-width: 40rem)");
    const isActive = () => mediaQuery.matches && isVisible(sheet);
    const onKeyDown = event => {
        if (!isActive() || event.key !== "Tab") {
            return;
        }

        const focusables = getFocusables(sheet);
        if (focusables.length === 0) {
            event.preventDefault();
            sheet.focus();
            return;
        }

        const first = focusables[0];
        const last = focusables[focusables.length - 1];
        const activePath = event.composedPath();
        if (!activePath.includes(sheet)) {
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
        if (!isActive() || !sheet.isConnected || sheet.contains(event.target)) {
            return;
        }

        const target = getFocusables(sheet)[0];
        if (target) {
            focusElement(target);
        }
    };

    states.set(root, {
        onFocusIn,
        onKeyDown,
        trigger
    });
    document.addEventListener("keydown", onKeyDown, true);
    document.addEventListener("focusin", onFocusIn, true);

    const target = getFocusables(sheet)[0];
    if (target) {
        requestAnimationFrame(() => focusElement(target));
    }
}

export function focusTrigger(root) {
    const trigger = root?.querySelector(".mobile-list-options-trigger");
    if (trigger && isVisible(trigger)) {
        focusElement(trigger);
    }
}

export function dispose(root) {
    deactivate(root, false);
}

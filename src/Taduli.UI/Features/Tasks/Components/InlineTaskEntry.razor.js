const ON_POINTER_OUTSIDE = "NotifyPointerOutsideAsync";
const listeners = new WeakMap();

export function sync(element, dotNetReference, isEditing, focusRetry) {
    let entry = listeners.get(element);

    if (!entry && isEditing) {
        let isInternalPointerActive = false;
        let clearInternalPointerTimer;
        const notifyOutside = async () => {
            try {
                await dotNetReference.invokeMethodAsync(ON_POINTER_OUTSIDE);
            } catch {
                // The Blazor circuit may have disconnected after this event.
            }
        };
        const pointerListener = async event => {
            const eventPath = event.composedPath();
            const isInsideEditor = eventPath.includes(element);
            isInternalPointerActive = isInsideEditor;
            if (!isInsideEditor) {
                await notifyOutside();
            }
        };
        const pointerEndListener = () => {
            clearTimeout(clearInternalPointerTimer);
            clearInternalPointerTimer = setTimeout(() => {
                isInternalPointerActive = false;
            }, 500);
        };
        const focusoutListener = async event => {
            if (isInternalPointerActive && event.relatedTarget === null) {
                return;
            }

            if (!element.contains(event.relatedTarget)) {
                await notifyOutside();
            }
        };

        document.addEventListener("pointerdown", pointerListener, true);
        document.addEventListener("pointerup", pointerEndListener, true);
        document.addEventListener("pointercancel", pointerEndListener, true);
        element.addEventListener("focusout", focusoutListener);
        entry = { pointerListener, pointerEndListener, focusoutListener };
        listeners.set(element, entry);
        focusInput(element);
    } else if (entry && !isEditing) {
        document.removeEventListener("pointerdown", entry.pointerListener, true);
        document.removeEventListener("pointerup", entry.pointerEndListener, true);
        document.removeEventListener("pointercancel", entry.pointerEndListener, true);
        element.removeEventListener("focusout", entry.focusoutListener);
        listeners.delete(element);
    }

    if (focusRetry) {
        element.querySelector("[data-inline-task-retry]")?.focus();
    }
}

function focusInput(element) {
    const input = element.querySelector("#quick-add-title");
    const target = input?.shadowRoot?.querySelector("input") ?? input;
    target?.focus();
}

export function dispose(element) {
    const entry = listeners.get(element);
    if (entry) {
        document.removeEventListener("pointerdown", entry.pointerListener, true);
        document.removeEventListener("pointerup", entry.pointerEndListener, true);
        document.removeEventListener("pointercancel", entry.pointerEndListener, true);
        element.removeEventListener("focusout", entry.focusoutListener);
        listeners.delete(element);
    }
}

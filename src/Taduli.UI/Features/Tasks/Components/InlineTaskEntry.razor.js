const ON_POINTER_OUTSIDE = "NotifyPointerOutsideAsync";
const listeners = new WeakMap();

export function sync(element, dotNetReference, isEditing, focusRetry) {
    let listener = listeners.get(element);

    if (!listener && isEditing) {
        listener = async event => {
            const eventPath = event.composedPath();
            if (!eventPath.includes(element)) {
                try {
                    await dotNetReference.invokeMethodAsync(ON_POINTER_OUTSIDE);
                } catch {
                    // The Blazor circuit may have disconnected after this event.
                }
            }
        };

        document.addEventListener("pointerdown", listener, true);
        listeners.set(element, listener);
    } else if (listener && !isEditing) {
        document.removeEventListener("pointerdown", listener, true);
        listeners.delete(element);
    }

    if (focusRetry) {
        element.querySelector("[data-inline-task-retry]")?.focus();
    }
}

export function dispose(element) {
    const listener = listeners.get(element);
    if (listener) {
        document.removeEventListener("pointerdown", listener, true);
        listeners.delete(element);
    }
}

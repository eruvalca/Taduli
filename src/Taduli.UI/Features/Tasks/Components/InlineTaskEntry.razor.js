const ON_POINTER_OUTSIDE = "NotifyPointerOutsideAsync";
const listeners = new WeakMap();

export function sync(element, dotNetReference, isEditing, focusRetry) {
    let entry = listeners.get(element);

    if (!entry && isEditing) {
        let isInternalPointerActive = false;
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
            setTimeout(() => {
                isInternalPointerActive = false;
            });
        };
        const focusoutListener = async event => {
            if (isInternalPointerActive) {
                return;
            }

            if (!element.contains(event.relatedTarget)) {
                await notifyOutside();
            }
        };

        document.addEventListener("pointerdown", pointerListener, true);
        element.addEventListener("focusout", focusoutListener);
        entry = { pointerListener, focusoutListener };
        listeners.set(element, entry);
    } else if (entry && !isEditing) {
        document.removeEventListener("pointerdown", entry.pointerListener, true);
        element.removeEventListener("focusout", entry.focusoutListener);
        listeners.delete(element);
    }

    if (focusRetry) {
        element.querySelector("[data-inline-task-retry]")?.focus();
    }
}

export function dispose(element) {
    const entry = listeners.get(element);
    if (entry) {
        document.removeEventListener("pointerdown", entry.pointerListener, true);
        element.removeEventListener("focusout", entry.focusoutListener);
        listeners.delete(element);
    }
}

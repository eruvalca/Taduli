const states = new WeakMap();

export function initialize(scope, component) {
    if (!scope?.isConnected || states.has(scope)) {
        return;
    }

    const onKeyDown = event => {
        if (!scope.isConnected
            || event.key !== "Escape"
            || !scope.contains(event.target)) {
            return;
        }

        event.stopPropagation();
        if (event.isComposing || event.keyCode === 229) {
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();
        component.invokeMethodAsync("CancelFromEscapeAsync");
    };

    document.addEventListener("keydown", onKeyDown, true);
    states.set(scope, onKeyDown);
}

export function dispose(scope) {
    const onKeyDown = states.get(scope);
    if (!onKeyDown) {
        return;
    }

    document.removeEventListener("keydown", onKeyDown, true);
    states.delete(scope);
}

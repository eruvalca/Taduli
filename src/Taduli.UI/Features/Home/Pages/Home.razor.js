export async function focusAfterRender(element) {
    await new Promise(resolve => {
        requestAnimationFrame(() => requestAnimationFrame(resolve));
    });

    if (element.isConnected) {
        element.focus();
    }
}

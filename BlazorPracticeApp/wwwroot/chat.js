window.scrollToBottom = function (elementId) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.scrollTop = el.scrollHeight;
};

window.clearUrlQuery = function () {
    const url = window.location.pathname + window.location.hash;
    window.history.replaceState(null, '', url);
};

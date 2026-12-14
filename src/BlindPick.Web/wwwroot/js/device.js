// Small browser helpers Blazor cannot do on its own.
window.app = window.app || {};

window.app.selectInput = () => document.activeElement?.select?.();

window.app.canShare = () => !!navigator.share;

window.app.share = async url => {
    try {
        await navigator.share({ title: 'BlindPick', url });
    } catch {
        // closed without sharing
    }
};

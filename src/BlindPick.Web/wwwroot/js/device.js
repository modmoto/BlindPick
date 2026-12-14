// Small browser helpers Blazor cannot do on its own.
window.app = window.app || {};

window.app.selectInput = () => document.activeElement?.select?.();

// a phone or tablet: the main pointer is a finger
window.app.blur = () => document.activeElement?.blur();

window.app.isHidden = () => document.hidden;

window.app.isTouch = () => matchMedia('(pointer: coarse)').matches;

// a list is read from its start: show that again after pasting and after leaving the field
const showStart = field => {
    if (field instanceof HTMLTextAreaElement) setTimeout(() => field.scrollTo(0, 0));
};
document.addEventListener('paste', e => showStart(e.target));
document.addEventListener('focusout', e => showStart(e.target));

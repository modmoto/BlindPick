// Small browser helpers Blazor cannot do on its own.
window.app = window.app || {};

window.app.selectInput = () => document.activeElement?.select?.();

// a phone or tablet: the main pointer is a finger
window.app.blur = () => document.activeElement?.blur();

window.app.isHidden = () => document.hidden;

window.app.isTouch = () => matchMedia('(pointer: coarse)').matches;

// Small browser helpers Blazor cannot do on its own.
window.app = window.app || {};

window.app.online = () => navigator.onLine;

// whether a server answers at all (the content is not read)
window.app.reachable = async url => {
    try {
        await fetch(`${url}/.well-known/openid-configuration`, { mode: 'no-cors', cache: 'no-store', signal: AbortSignal.timeout(3000) });
        return true;
    } catch {
        return false;
    }
};

// the stored values whose key starts with the prefix, by the rest of the key
window.app.stored = prefix => Object.fromEntries(Object.keys(localStorage)
    .filter(key => key.startsWith(prefix))
    .map(key => [key.slice(prefix.length), localStorage.getItem(key)]));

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

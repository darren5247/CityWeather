// wwwroot/js/storage.js
export function get(key)  { return window.localStorage.getItem(key); }
export function set(key,v){ window.localStorage.setItem(key, v); }
export function remove(key){ window.localStorage.removeItem(key); }

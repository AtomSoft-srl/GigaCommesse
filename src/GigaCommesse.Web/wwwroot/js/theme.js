window.GigaTheme = {
    // Preferisce il data-theme già impostato da SSR; poi localStorage; poi "ardesia" come ultima rete.
    get: () => document.documentElement.getAttribute('data-theme')
              || localStorage.getItem('giga-theme')
              || 'ardesia',
    set: (name) => {
        localStorage.setItem('giga-theme', name);
        document.documentElement.setAttribute('data-theme', name);
    }
};

window.GigaUtils = {
    submitForm:   (id) => document.getElementById(id)?.submit(),
    focusElement: (id) => document.getElementById(id)?.focus()
};

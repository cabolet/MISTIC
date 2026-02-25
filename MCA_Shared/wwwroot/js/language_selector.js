/* File: Language_Selector.js 
    Purpose: Afhandelen van taalwissel en dropdown interactie.
*/

function toggleLangDrop() {
    var list = document.getElementById("lang-list");
    if (list) {
        list.classList.toggle("show");
    }
}

function selectLanguage(isoCode) {
    // 1. Maak een URLSearchParams object van de huidige query string
    const urlParams = new URLSearchParams(window.location.search);

    // 2. Zet de handler en de gekozen cultuur (iso2 code)
    urlParams.set('handler', 'ChangeLanguage');
    urlParams.set('culture', isoCode);

    // 3. Verwijder de returnUrl uit de params om de URL schoon te houden
    // We gebruiken de pathname van de huidige pagina
    const newUrl = window.location.pathname + '?' + urlParams.toString();

    // 4. Voer de redirect uit naar de server-side handler
    window.location.href = newUrl;
}

// Sluit menu als je ernaast klikt
window.addEventListener('click', function (event) {
    // Check of de klik BUITEN de selector was
    if (!event.target.closest('.language-selector')) {
        var list = document.getElementById("lang-list");
        if (list && list.classList.contains('show')) {
            list.classList.remove("show");
        }
    }
});

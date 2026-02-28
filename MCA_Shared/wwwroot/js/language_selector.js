/* File: Language_Selector.js 
    Purpose: Afhandelen van taalwissel en dropdown interactie.
*/

function toggleLangDrop() {
    var list = document.getElementById("lang-list");
    if (list) {
        list.classList.toggle("show");
    }
}

function selectLanguage(isoCode, num) {
    // Navigeer naar de SetLanguage Razor Page die sessie + cookie zet
    window.location.href = `/FRAMESET/HEADER/SetLanguage?iso=${isoCode}&num=${num}`;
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

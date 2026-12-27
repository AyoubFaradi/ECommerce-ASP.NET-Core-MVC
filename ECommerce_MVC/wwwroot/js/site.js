// JavaScript natif, sans bibliothèque.
// Les contrôles importants restent faits côté serveur : ce fichier améliore seulement le confort.

// 1. Ajoute l'attribut HTML "required" aux champs marqués [Required] dans les ViewModels.
document.querySelectorAll("[data-val-required]").forEach(function (field) {
    if (field.type !== "checkbox" && field.type !== "hidden") {
        field.required = true;
    }
});

// 2. Demande une confirmation avant d'envoyer un formulaire qui possède l'attribut data-confirm.
const confirmDialog = document.getElementById("confirm-dialog");
let formToConfirm = null;

document.querySelectorAll("form[data-confirm]").forEach(function (form) {
    form.addEventListener("submit", function (event) {
        event.preventDefault();
        formToConfirm = form;
        document.getElementById("confirm-text").textContent = form.dataset.confirm;
        confirmDialog.showModal();
    });
});

if (confirmDialog) {
    confirmDialog.addEventListener("close", function () {
        if (confirmDialog.returnValue === "yes" && formToConfirm) {
            // submit() envoie le formulaire sans redéclencher l'évènement "submit".
            formToConfirm.submit();
        }
        confirmDialog.returnValue = "";
    });
}

// 3. Envoie automatiquement le formulaire quand la valeur d'un champ data-auto-submit change.
document.querySelectorAll("[data-auto-submit]").forEach(function (field) {
    field.addEventListener("change", function () {
        field.form.requestSubmit();
    });
});

// 4. Affiche un aperçu de l'image choisie dans le formulaire produit.
const imageInput = document.getElementById("ImageFile");
if (imageInput) {
    imageInput.addEventListener("change", function () {
        if (imageInput.files.length > 0) {
            document.getElementById("image-preview").src = URL.createObjectURL(imageInput.files[0]);
        }
    });
}

// 5. Bouton d'impression de la facture.
document.querySelectorAll("[data-print]").forEach(function (button) {
    button.addEventListener("click", function () { window.print(); });
});

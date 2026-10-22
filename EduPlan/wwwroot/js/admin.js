document.addEventListener("DOMContentLoaded", function () {
    const adminForms = document.querySelectorAll(
        "form[data-admin-confirm]"
    );

    adminForms.forEach(function (form) {
        form.addEventListener("submit", function (event) {
            const message =
                form.dataset.adminConfirm ||
                "Sigur vrei să continui?";

            if (!confirm(message)) {
                event.preventDefault();
            }
        });
    });
});
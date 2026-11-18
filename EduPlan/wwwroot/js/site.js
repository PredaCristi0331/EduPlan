"use strict";

document.addEventListener("DOMContentLoaded", function () {
    const maxFileSize = 12 * 1024 * 1024;

    const fileInputs = document.querySelectorAll(
        'input[type="file"]'
    );

    fileInputs.forEach(function (input) {
        input.addEventListener("change", function () {
            const file = input.files[0];

            if (!file) {
                return;
            }

            if (file.size > maxFileSize) {
                alert(
                    "The file cannot be larger than 12 MB."
                );

                input.value = "";
            }
        });
    });

    const confirmationForms = document.querySelectorAll(
        "form[data-confirm]"
    );

    confirmationForms.forEach(function (form) {
        form.addEventListener("submit", function (event) {
            const message =
                form.dataset.confirm ||
                "Are you sure you want to continue?";

            if (!window.confirm(message)) {
                event.preventDefault();
            }
        });
    });

    const dismissibleAlerts = document.querySelectorAll(
        ".alert-dismissible"
    );

    dismissibleAlerts.forEach(function (alertElement) {
        window.setTimeout(function () {
            alertElement.classList.remove("show");
        }, 8000);
    });

    const checkoutForm = document.querySelector(
        "#checkout-form"
    );

    if (checkoutForm) {
        checkoutForm.addEventListener("submit", function () {
            const submitButton = checkoutForm.querySelector(
                "[data-checkout-submit]"
            );

            if (submitButton) {
                submitButton.disabled = true;
                submitButton.textContent =
                    "Processing...";
            }
        });
    }
});
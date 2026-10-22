document.addEventListener("DOMContentLoaded", function () {
    const clearForms = document.querySelectorAll(
        'form[data-cart-clear="true"]'
    );

    clearForms.forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (!confirm("Sigur vrei să golești coșul?")) {
                event.preventDefault();
            }
        });
    });
});
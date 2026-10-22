document.addEventListener("DOMContentLoaded", function () {
    const fileInputs = document.querySelectorAll(
        'input[type="file"]'
    );

    fileInputs.forEach(function (input) {
        input.addEventListener("change", function () {
            const file = input.files[0];
            const fileNameElement =
                document.querySelector(
                    `[data-file-name-for="${input.id}"]`
                );

            if (!file) {
                return;
            }

            if (file.size > 10 * 1024 * 1024) {
                alert("Fișierul nu poate depăși 10 MB.");
                input.value = "";
                return;
            }

            if (fileNameElement) {
                fileNameElement.textContent =
                    `Fișier selectat: ${file.name}`;
            }
        });
    });
});
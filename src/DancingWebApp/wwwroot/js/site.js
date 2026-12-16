// DanceHub – клиентска логика. Всичко е в този файл, без вграден JavaScript в страниците,
// за да може Content-Security-Policy да забранява inline скриптове.
(function () {
    "use strict";

    // Потвърждение преди опасни действия: <form data-confirm="Сигурни ли сте?">
    document.addEventListener("submit", function (event) {
        var form = event.target;
        var message = form.getAttribute && form.getAttribute("data-confirm");
        if (message && !window.confirm(message)) {
            event.preventDefault();
        }
    });

    // Филтрите не изпращат празните полета, за да е адресът кратък и четим: <form data-clean-query>
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (event.defaultPrevented || !form.hasAttribute || !form.hasAttribute("data-clean-query")) {
            return;
        }
        Array.prototype.forEach.call(form.elements, function (field) {
            if (field.name && !field.disabled && field.value === "" && field.type !== "submit") {
                field.disabled = true;
                window.setTimeout(function () { field.disabled = false; }, 0);
            }
        });
    });

    // Защита от двойно изпращане: след изпращане на POST форма бутоните ѝ се заключват,
    // за да не се подаде една и съща заявка два пъти (напр. двоен клик върху „Запиши ме“).
    // Заключването става след текущия обработчик, за да се изпрати стойността на натиснатия бутон.
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (event.defaultPrevented || !form.getAttribute || (form.getAttribute("method") || "").toLowerCase() !== "post") {
            return;
        }
        var buttons = form.querySelectorAll("button[type='submit'], button:not([type]), input[type='submit']");
        window.setTimeout(function () {
            Array.prototype.forEach.call(buttons, function (button) {
                button.disabled = true;
                button.setAttribute("data-submit-locked", "");
            });
        }, 0);
    });

    // При връщане назад браузърът може да покаже страницата от кеша – бутоните се отключват.
    window.addEventListener("pageshow", function () {
        document.querySelectorAll("[data-submit-locked]").forEach(function (button) {
            button.disabled = false;
            button.removeAttribute("data-submit-locked");
        });
    });

    // Автоматично изпращане на филтъра при смяна на падащо меню: <select data-autosubmit>
    document.addEventListener("change", function (event) {
        var element = event.target;
        if (element.hasAttribute && element.hasAttribute("data-autosubmit") && element.form) {
            // requestSubmit задейства и обработчиците на "submit" (напр. data-clean-query).
            if (element.form.requestSubmit) {
                element.form.requestSubmit();
            } else {
                element.form.submit();
            }
        }
    });

    // Съобщенията за успех изчезват сами след няколко секунди.
    document.querySelectorAll(".alert-success[data-autohide]").forEach(function (alert) {
        window.setTimeout(function () {
            if (window.bootstrap) {
                window.bootstrap.Alert.getOrCreateInstance(alert).close();
            }
        }, 6000);
    });

    // Зависими падащи менюта: показват се само инструкторите на избраната школа.
    // <select data-filter-by="#SchoolId"> с <option data-school="1">
    document.querySelectorAll("select[data-filter-by]").forEach(function (select) {
        var source = document.querySelector(select.getAttribute("data-filter-by"));
        if (!source) {
            return;
        }
        var apply = function () {
            var school = source.value;
            select.querySelectorAll("optgroup[data-school], option[data-school]").forEach(function (item) {
                var visible = !school || item.getAttribute("data-school") === school;
                item.hidden = !visible;
                item.disabled = !visible;
            });
            var current = select.options[select.selectedIndex];
            if (current && current.disabled) {
                select.value = "";
            }
        };
        source.addEventListener("change", apply);
        apply();
    });

    // Брояч на оставащите символи: <textarea data-maxlength-counter="#id">
    document.querySelectorAll("[data-maxlength-counter]").forEach(function (field) {
        var counter = document.querySelector(field.getAttribute("data-maxlength-counter"));
        var max = parseInt(field.getAttribute("maxlength"), 10);
        if (!counter || !max) {
            return;
        }
        var update = function () { counter.textContent = (max - field.value.length) + " символа остават"; };
        field.addEventListener("input", update);
        update();
    });
})();

// Клиентската валидация на числа приема и десетична запетая (12,50), както сървърът.
(function ($) {
    "use strict";
    if (!$ || !$.validator) {
        return;
    }
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(String(value).trim());
    };
    $.validator.methods.range = function (value, element, param) {
        var number = parseFloat(String(value).replace(",", "."));
        return this.optional(element) || (number >= param[0] && number <= param[1]);
    };
})(window.jQuery);

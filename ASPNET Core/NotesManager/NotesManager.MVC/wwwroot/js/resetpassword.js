window.OnCallbackChallenge = function (token) {
    $("#submit-btn").attr("disabled", false);
}

$(function () {
    const $password = $("#Password");

    $password.on("input", function () {
        updatePasswordHints($(this).val());
    });

    updatePasswordHints($password.val());
});

$(function () {
    //#region Appearance
    let themeoptions$ = $(".theme-option");

    // Highlight the button of the current theme
    function highlightTheme() {
        let current_theme = localStorage.getItem("notewell-theme") || "light";
        themeoptions$.removeClass("btn-active");
        themeoptions$.filter(`[data-theme-value="${current_theme}"]`).addClass("btn-active");
    }

    themeoptions$.on("click", function () {
        let current_theme = localStorage.getItem("notewell-theme") || "light";
        // Reuse the navbar toggle so the theme and logo change in one place
        if ($(this).data("theme-value") !== current_theme) {
            $("#theme-toggle").trigger("click");
        }
        highlightTheme();
    });

    // Keep in sync when the navbar toggle is used
    $("#theme-toggle").on("click", highlightTheme);

    highlightTheme();
    //#endregion
});

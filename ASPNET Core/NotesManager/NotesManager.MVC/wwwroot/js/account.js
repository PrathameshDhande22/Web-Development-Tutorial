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

    //#region Download Data
    let $downloadButton = $("#download-data");
    let $downloadLoading = $downloadButton.find(".loading");

    $downloadButton.on("click", function () {
        // Prevent duplicate calls while a download is in progress
        setLoading(true);

        $.ajax({
            url: "/Account/Export",
            method: "GET",
            xhrFields: { responseType: "blob" },
            success: function (data, status, xhr) {
                // Trigger the browser download
                let filename = "notes-backup.csv";
                let disposition = xhr.getResponseHeader("Content-Disposition") || "";
                let match = disposition.match(/filename="?([^";]+)"?/);
                if (match) filename = match[1];

                let url = window.URL.createObjectURL(data);
                let link = document.createElement("a");
                link.href = url;
                link.download = filename;
                link.click();
                window.URL.revokeObjectURL(url);

                showToast("Backup downloaded", "success");
            },
            error: function () {
                showToast("Failed to download your data", "error");
            },
            complete: function () {
                setLoading(false);
            }
        })
    })

    /**
     * Shows or hides the loading on the download button.
     * @param {Boolean} enable - Whether to show or hide the loading
     */
    function setLoading(enable) {
        $downloadButton.prop("disabled", enable);
        $downloadLoading.toggleClass("hidden", !enable);
    }
    //#endregion
});

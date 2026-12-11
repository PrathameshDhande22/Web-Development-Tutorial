$(function () {
    // Elements declaration
    let $dialog = $("#role_dialog");
    let $confirmButton = $("#confirm-role-change");
    let $confirmLoading = $confirmButton.find(".loading");

    // User details from the dialog data attributes
    let userId = $dialog.data("userId");
    let userName = $dialog.data("userName");

    // The toggle that was clicked (used after the user confirms)
    let $selectedToggle = null;

    //#region Role Toggle
    $(".role-toggle").on("click", function (e) {
        // Do not change the toggle yet, first ask for confirmation
        e.preventDefault();

        $selectedToggle = $(this);
        let roleName = $selectedToggle.data("roleName");

        // Toggle is currently OFF -> we are assigning, currently ON -> we are removing
        let toEnable = !$selectedToggle.prop("checked");

        // Fill the dialog based on assign or remove
        if (toEnable) {
            $("#role-dialog-title").text(`Assign the ${roleName} role?`);
            $("#role-dialog-message").text(`${userName} will gain ${roleName} access and be signed out of active sessions.`);
            $("#confirm-role-text").text("Assign role");
            $confirmButton.removeClass("bg-red-500").addClass("btn-primary");
        } else {
            $("#role-dialog-title").text(`Remove the ${roleName} role?`);
            $("#role-dialog-message").text(`${userName} will lose ${roleName} access and be signed out of active sessions.`);
            $("#confirm-role-text").text("Remove role");
            $confirmButton.removeClass("btn-primary").addClass("bg-red-500");
        }

        role_dialog.showModal();
    })

    $confirmButton.on("click", function () {
        let toEnable = !$selectedToggle.prop("checked");

        showLoading(true);

        $.ajax({
            method: "POST",
            url: $dialog.data("url"),
            contentType: "application/json",
            data: JSON.stringify({
                userId: userId,
                role: $selectedToggle.data("role"),
                toEnable: toEnable
            }),
            success: function (response) {
                // Now change the toggle as the role is updated
                $selectedToggle.prop("checked", toEnable);
                showToast(response?.message || "Role updated", "success");
            },
            error: function (xhr) {
                showToast(xhr.responseJSON?.message || "Unable to update the role.", "error");
            },
            complete: function () {
                showLoading(false);
                role_dialog.close();
            }
        })
    })

    /**
     * Shows or hides the loading on the confirm button.
     * @param {Boolean} enable - Whether to show or hide the loading
     */
    function showLoading(enable) {
        $confirmButton.prop("disabled", enable);
        $confirmLoading.toggleClass("hidden", !enable);
    }
    //#endregion

    //#region Claim Toggle
    let $claimDialog = $("#claim_dialog");
    let $claimConfirmButton = $("#confirm-claim-change");
    let $claimConfirmLoading = $claimConfirmButton.find(".loading");
    let $selectedClaimToggle = null;
    let claimToEnable = false;

    $(".claim-toggle").on("click", function (e) {
        // Do not change the toggle yet, first ask for confirmation
        e.preventDefault();

        $selectedClaimToggle = $(this);
        let claimName = $selectedClaimToggle.data("claimName");

        // The browser already toggled the checkbox, so checked is the new state
        claimToEnable = $selectedClaimToggle.prop("checked");
        let toEnable = claimToEnable;

        if (toEnable) {
            $("#claim-dialog-title").text(`Grant the ${claimName} claim?`);
            $("#claim-dialog-message").text(`${userName} will gain the ${claimName} permission and be signed out of active sessions.`);
            $("#confirm-claim-text").text("Grant claim");
            $claimConfirmButton.removeClass("bg-red-500").addClass("btn-primary");
        } else {
            $("#claim-dialog-title").text(`Revoke the ${claimName} claim?`);
            $("#claim-dialog-message").text(`${userName} will lose the ${claimName} permission and be signed out of active sessions.`);
            $("#confirm-claim-text").text("Revoke claim");
            $claimConfirmButton.removeClass("btn-primary").addClass("bg-red-500");
        }

        claim_dialog.showModal();
    })

    $claimConfirmButton.on("click", function () {
        let toEnable = claimToEnable;

        $claimConfirmButton.prop("disabled", true);
        $claimConfirmLoading.removeClass("hidden");

        $.ajax({
            method: "POST",
            url: $claimDialog.data("url"),
            contentType: "application/json",
            data: JSON.stringify({
                id: userId,
                claimType: $selectedClaimToggle.data("claimType"),
                claimValue: $selectedClaimToggle.data("claimValue")
            }),
            success: function (response) {
                // Now change the toggle as the claim is updated
                $selectedClaimToggle.prop("checked", toEnable);
                showToast(response?.message || "Claim updated", "success");
            },
            error: function (xhr) {
                showToast(xhr.responseJSON?.message || "Unable to update the claim.", "error");
            },
            complete: function () {
                $claimConfirmButton.prop("disabled", false);
                $claimConfirmLoading.addClass("hidden");
                claim_dialog.close();
            }
        })
    })
    //#endregion
})

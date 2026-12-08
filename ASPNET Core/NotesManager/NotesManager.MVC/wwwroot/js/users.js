$(function () {
    let $form = $("#users-search-form");
    let $searchBox = $("#user-search-box");

    // Search box: wait until the user stops typing for 500ms, then submit the form (debounce)
    let searchTimeout;
    $searchBox.on("input", function () {
        clearTimeout(searchTimeout);
        searchTimeout = setTimeout(function () {
            $form.trigger("submit");
        }, 500);
    })

    // Role dropdown: submit the form as soon as the role is changed
    $("#user-role").on("change", function () {
        $form.trigger("submit");
    })

    // After the page reloads, put the cursor back at the end of the search text
    // so the user can continue typing
    let searchText = $searchBox.val();
    if (searchText) {
        $searchBox.trigger("focus");
        $searchBox[0].setSelectionRange(searchText.length, searchText.length);
    }
})

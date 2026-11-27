$(function () {
    $(document).on('click', '#book-list a.page-link', function (event) {
        event.preventDefault();

        var url = $(this).attr('href');

        if (!url) {
            return;
        }

        $('#book-list').load(url);
    });
});

// menüde bulunulan sayfanın bağlantısını vurgula (en uzun eşleşen adres seçiliyor)
$(function () {
    var yol = window.location.pathname.toLowerCase();
    var secilen = null;
    var enUzun = 0;

    $('#anaMenu .nav-link[href]').each(function () {
        var href = ($(this).attr('href') || '').toLowerCase();
        if (href.length > 1 && yol.indexOf(href) === 0 && href.length > enUzun) {
            secilen = this;
            enUzun = href.length;
        }
    });

    if (secilen) {
        $(secilen).addClass('active').attr('aria-current', 'page');
    }
});

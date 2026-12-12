// Sitenin ortak JavaScript kodu (jQuery ile).

// Bilgi/hata mesajı birkaç saniye sonra kendiliğinden kaybolur.
$(function () {
    setTimeout(function () { $('.bilgi-mesaji').fadeOut(400); }, 5000);
});

// Silme onay penceresi (_SilModal).
// Bootstrap modal açılırken "show.bs.modal" olayını tetikler; e.relatedTarget, modali açan "Sil" düğmesidir.
$(function () {
    $('#silModal').on('show.bs.modal', function (e) {
        var dugme = $(e.relatedTarget);
        $('#silForm').attr('action', dugme.data('url'));   // POST /Admin/Hizmet/Sil/5 gibi
        $('#silKayitAdi').text(dugme.data('ad'));           // .text() HTML'i kaçırır, isim güvenle yazılır
    });
});

// Fotoğraf seçilince formda önizleme göster (sunucuya gitmeden, tarayıcıda).
$(function () {
    $('#Fotograf').on('change', function () {
        var dosya = this.files && this.files[0];
        if (!dosya) return;
        $('#fotoOnizleme').attr('src', URL.createObjectURL(dosya)).removeClass('d-none');
        $('#FotografiKaldir').prop('checked', false);
    });
});

// data-onay özelliği olan formlar göndermeden önce onay sorar (örneğin randevu iptali).
$(function () {
    $(document).on('submit', 'form[data-onay]', function (e) {
        if (!confirm($(this).data('onay'))) e.preventDefault();
    });
});

// Ret penceresi (_RetModal): silme penceresiyle aynı yöntem; açılırken neden alanı temizlenir.
$(function () {
    $('#retModal').on('show.bs.modal', function (e) {
        var dugme = $(e.relatedTarget);
        $('#retForm').attr('action', dugme.data('url'));
        $('#retKayitAdi').text(dugme.data('ad'));
        $('#retNeden').val('');
    });
});

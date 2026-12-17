// Randevu alma sayfası: hizmet seçilince o hizmeti veren hekimler, hekim ve gün seçilince boş saatler
// sunucudan JSON olarak alınır ($.getJSON) ve sayfa yenilenmeden listelenir.
$(function () {
    var $form = $('#randevuForm');
    var $hizmet = $('#HizmetId'), $hekim = $('#VeterinerId'), $gun = $('#Gun'), $saatler = $('#saatler');
    var seciliHekim = String($form.data('secili-hekim') || '');
    var seciliSaat = String($form.data('secili-saat') || '');

    function bilgi(metin) {
        $saatler.empty().append($('<p class="text-secondary mb-0">').text(metin));
    }

    function hekimleriYukle() {
        var hizmetId = $hizmet.val();
        $hekim.empty().append('<option value="">Önce hizmet seçin</option>').prop('disabled', true);
        $('#hekimUzmanlik').text('');
        if (!hizmetId) { saatleriYukle(); return; }

        $.getJSON($form.data('hekim-url'), { hizmetId: hizmetId }).done(function (hekimler) {
            $hekim.empty().append('<option value="">Seçin</option>');
            $.each(hekimler, function (_, h) {
                // .text() ile yazıyoruz: isimler HTML olarak yorumlanmaz
                $('<option>').val(h.id).text(h.ad).data('uzmanliklar', h.uzmanliklar).appendTo($hekim);
            });
            $hekim.prop('disabled', false);
            // Tek hekim varsa ya da önceden seçiliyse onu seç
            if (seciliHekim && $hekim.find('option[value="' + seciliHekim + '"]').length) $hekim.val(seciliHekim);
            else if (hekimler.length === 1) $hekim.val(hekimler[0].id);
            seciliHekim = '';
            uzmanlikGoster();
            saatleriYukle();
        });
    }

    function uzmanlikGoster() {
        var u = $hekim.find('option:selected').data('uzmanliklar');
        $('#hekimUzmanlik').text(u && u.length ? 'Uzmanlık: ' + u.join(', ') : '');
    }

    function saatleriYukle() {
        var veri = { veterinerId: $hekim.val(), hizmetId: $hizmet.val(), gun: $gun.val() };
        // Değiştirme sayfasında: randevunun kendi eski saati dolu sayılmasın.
        if ($form.data('haric-id')) veri.haricRandevuId = $form.data('haric-id');
        if (!veri.veterinerId || !veri.hizmetId || !veri.gun) {
            bilgi('Hizmet, hekim ve gün seçince boş saatler burada görünür.');
            return;
        }
        bilgi('Boş saatler yükleniyor…');
        $.getJSON($form.data('saat-url'), veri).done(function (saatler) {
            if (saatler.length === 0) {
                bilgi('Bu gün için boş saat yok. Hekim o gün çalışmıyor ya da tüm saatler dolu; başka bir gün deneyin.');
                return;
            }
            $saatler.empty();
            $.each(saatler, function (i, saat) {
                // Her saat bir radio düğmesi; seçilen saat formla "Saat" adıyla gönderilir.
                var id = 'saat-' + i;
                $('<input type="radio" class="btn-check" name="Saat">').attr('id', id).val(saat)
                    .prop('checked', saat === seciliSaat).appendTo($saatler);
                $('<label class="btn saat-dugme">').attr('for', id).text(saat).appendTo($saatler);
            });
            seciliSaat = '';
        }).fail(function () {
            bilgi('Saatler yüklenemedi. Sayfayı yenileyip tekrar deneyin.');
        });
    }

    $hizmet.on('change', hekimleriYukle);
    $hekim.on('change', function () { uzmanlikGoster(); saatleriYukle(); });
    $gun.on('change', saatleriYukle);
    $saatler.on('change', 'input[name="Saat"]', function () { $('#saatHata').text(''); });

    // Saat seçilmeden gönderilmesin (radio'lar sonradan eklendiği için jQuery Validation onları bilmez).
    $form.on('submit', function (e) {
        if (!$saatler.find('input[name="Saat"]:checked').length) {
            e.preventDefault();
            $('#saatHata').text('Boş saatlerden birini seçin.');
        }
    });

    if ($hizmet.val()) hekimleriYukle();
});

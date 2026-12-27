// =====================================================================
// ÖN YÜZ (FRONTEND) JAVASCRIPT KODU
// Tüm işlemler ASP.NET Minimal API (Program.cs) üzerindeki adreslere
// standart fetch() ile istek atıp gelen JSON verisini tablolara yazar.
// =====================================================================

let paketListesi = [];
let aracListesi = [];
let musteriListesi = [];

// Güvenli metin yazdırma yardımcısı (XSS koruması)
function temiz(deger) {
    if (deger === null || deger === undefined) return "";
    return String(deger)
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#39;");
}

// Ekranda yeşil (başarı) veya kırmızı (Trigger / Kısıt hatası) mesaj gösterme
function mesajGoster(metin, hataMi = false) {
    const kutu = document.getElementById("bildirimKutusu");
    const sinif = hataMi ? "alert-danger" : "alert-success";
    const baslik = hataMi ? "Veritabanı / İşlem Uyarısı:" : "Başarılı:";

    kutu.innerHTML = `
        <div class="alert ${sinif} alert-dismissible fade show shadow-sm" role="alert">
            <strong>${baslik}</strong> ${temiz(metin)}
            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Kapat"></button>
        </div>`;
    window.scrollTo({ top: 0, behavior: "smooth" });
}

// ---------------------------------------------------------------------
// 1. SAYFA AÇILDIĞINDA TÜM VERİLERİ YÜKLE
// ---------------------------------------------------------------------
async function tumVerileriYukle() {
    const bagliMi = await baglantiKontrolEt();
    if (!bagliMi) return;

    await Promise.all([
        sabitVerileriYukle(),
        musterileriYukle(),
        araclariYukle(),
        raporOzetiniYukle(),
        arsiviYukle()
    ]);
}

// SQL Server bağlantısını kontrol et (/api/durum)
async function baglantiKontrolEt() {
    const rozet = document.getElementById("dbDurumRozeti");
    try {
        const yanit = await fetch("/api/durum");
        const veri = await yanit.json();
        if (yanit.ok && veri.basarili) {
            rozet.className = "badge bg-success";
            rozet.textContent = "SQL Server Bağlı";
            return true;
        }
        rozet.className = "badge bg-danger";
        rozet.textContent = "Bağlantı Hatası";
        mesajGoster(veri.hata || "Veritabanına bağlanılamadı. Sağ üstten 'SQL Dosyalarını Yükle' butonunu deneyebilirsiniz.", true);
        return false;
    } catch {
        rozet.className = "badge bg-danger";
        rozet.textContent = "Sunucu Kapalı";
        return false;
    }
}

// Paketler, Parçalar ve Teknisyenleri seçim kutularına doldur (/api/sabit-veriler)
async function sabitVerileriYukle() {
    const yanit = await fetch("/api/sabit-veriler");
    if (!yanit.ok) return;
    const veri = await yanit.json();
    paketListesi = veri.paketler;

    // Paket seçim kutuları
    const paketOptions = veri.paketler
        .map(p => `<option value="${p.paketId}">${temiz(p.paketAdi)} (${p.ucret} TL)</option>`)
        .join("");
    document.getElementById("raporPaketId").innerHTML = paketOptions;
    document.getElementById("txPaketId").innerHTML = paketOptions;

    // İlk paketin ücretini varsayılan tutar olarak yaz
    if (paketListesi.length > 0) {
        document.getElementById("raporTutar").value = paketListesi[0].ucret;
        document.getElementById("txTutar").value = paketListesi[0].ucret;
    }

    // Parça seçim kutuları
    const parcaOptions = veri.parcalar
        .map(p => `<option value="${p.parcaId}">${temiz(p.parcaAdi)} (${temiz(p.kategori)})</option>`)
        .join("");
    document.getElementById("detayParcaId").innerHTML = parcaOptions;
    document.getElementById("txParca1Id").innerHTML = parcaOptions;
    document.getElementById("txParca2Id").innerHTML = parcaOptions;
    // Transaction formunda 2. parçayı varsayılan olarak farklı seç
    if (veri.parcalar.length > 1) {
        document.getElementById("txParca2Id").value = veri.parcalar[1].parcaId;
    }

    // Teknisyen seçim kutuları
    const teknisyenOptions = veri.teknisyenler
        .map(t => `<option value="${t.teknisyenId}">${temiz(t.adSoyad)} - ${temiz(t.uzmanlik)}</option>`)
        .join("");
    document.getElementById("detayTeknisyenId").innerHTML = teknisyenOptions;
    document.getElementById("txTeknisyen1Id").innerHTML = teknisyenOptions;
    document.getElementById("txTeknisyen2Id").innerHTML = teknisyenOptions;
}

// Müşterileri tabloya ve araç ekleme formuna doldur (/api/musteriler)
async function musterileriYukle() {
    const yanit = await fetch("/api/musteriler");
    if (!yanit.ok) return;
    const liste = await yanit.json();
    musteriListesi = liste;

    document.getElementById("tabloMusteriler").innerHTML = liste.map(m => `
        <tr>
            <td>${m.musteriId}</td>
            <td class="fw-semibold">${temiz(m.ad)} ${temiz(m.soyad)}</td>
            <td>${temiz(m.telefon)}</td>
            <td>${temiz(m.email)}</td>
            <td>${temiz(m.adres)}</td>
            <td>
                <button type="button" class="btn btn-sm btn-outline-primary btn-musteri-duzenle" data-musteri-id="${m.musteriId}">
                    Düzenle
                </button>
            </td>
        </tr>`).join("");

    document.getElementById("aracMusteriId").innerHTML = liste
        .map(m => `<option value="${m.musteriId}">${temiz(m.ad)} ${temiz(m.soyad)} (${temiz(m.telefon)})</option>`)
        .join("");
}

// Araçları tabloya ve rapor formuna doldur (/api/araclar)
async function araclariYukle() {
    const yanit = await fetch("/api/araclar");
    if (!yanit.ok) return;
    aracListesi = await yanit.json();

    document.getElementById("tabloAraclar").innerHTML = aracListesi.map(a => `
        <tr>
            <td>${a.aracId}</td>
            <td><span class="badge bg-dark">${temiz(a.plaka)}</span></td>
            <td>${temiz(a.marka)} ${temiz(a.model)}</td>
            <td>${a.modelYili}</td>
            <td>${temiz(a.yakitTuru)} / ${temiz(a.vitesTuru)}</td>
            <td class="fw-semibold">${a.mevcutKm.toLocaleString("tr-TR")} KM</td>
            <td>${temiz(a.musteriAdSoyad)}</td>
            <td>
                <button type="button" class="btn btn-sm btn-outline-danger btn-arac-sil" data-arac-id="${a.aracId}" data-plaka="${temiz(a.plaka)}">
                    Sil (Arşivle)
                </button>
            </td>
        </tr>`).join("");

    // Yeni rapor ve Transaction formlarındaki araç seçim kutuları
    const aracOptions = aracListesi
        .map(a => `<option value="${a.aracId}">${temiz(a.plaka)} - ${temiz(a.marka)} ${temiz(a.model)} (Mevcut: ${a.mevcutKm} KM)</option>`)
        .join("");
    document.getElementById("raporAracId").innerHTML = aracOptions;
    document.getElementById("txAracId").innerHTML = aracOptions;

    if (aracListesi.length > 0) {
        document.getElementById("raporGelisKm").value = aracListesi[0].mevcutKm;
        document.getElementById("txGelisKm").value = aracListesi[0].mevcutKm;
    }
}

// 1. View: Rapor Özetini tabloya doldur (/api/rapor-ozeti)
async function raporOzetiniYukle() {
    const yanit = await fetch("/api/rapor-ozeti");
    if (!yanit.ok) return;
    const liste = await yanit.json();

    document.getElementById("tabloRaporOzeti").innerHTML = liste.map(r => `
        <tr>
            <td>#${r.raporId}</td>
            <td><small>${temiz(r.tarih)}</small></td>
            <td>
                <span class="badge bg-dark">${temiz(r.plaka)}</span><br>
                <small>${temiz(r.aracBilgisi)}</small>
            </td>
            <td>${temiz(r.musteriAdSoyad)}</td>
            <td>${r.gelisKm.toLocaleString("tr-TR")} KM</td>
            <td>
                <span class="fw-semibold">${temiz(r.paketAdi)}</span><br>
                <small class="text-success fw-bold">${r.toplamTutar} TL</small>
            </td>
            <td>
                <button type="button" class="btn btn-sm btn-info btn-karne-ac"
                        data-rapor-id="${r.raporId}" data-plaka="${temiz(r.plaka)}">
                    Karne &amp; Parça İşle
                </button>
            </td>
        </tr>`).join("");
}

// 2. View: Seçili Raporun 3'lü İlişki Karnesini yükle (/api/rapor-karne/{id})
async function raporKarnesiniAc(raporId, plaka) {
    document.getElementById("karneBolumu").hidden = false;
    document.getElementById("detayRaporId").value = raporId;
    document.getElementById("seciliRaporEtiketi").textContent = `Rapor #${raporId} (${plaka})`;

    const yanit = await fetch(`/api/rapor-karne/${raporId}`);
    if (!yanit.ok) return;
    const liste = await yanit.json();

    const tbody = document.getElementById("tabloRaporKarne");
    if (liste.length === 0) {
        tbody.innerHTML = `<tr><td colspan="6" class="text-center text-muted py-3">Bu rapora henüz parça incelemesi eklenmemiş. Yukarıdaki formdan ekleyebilirsiniz.</td></tr>`;
        return;
    }

    tbody.innerHTML = liste.map(d => {
        let rozetRenk = "bg-success";
        if (d.parcaDurumu === "Boyali") rozetRenk = "bg-warning text-dark";
        if (d.parcaDurumu === "Degisen") rozetRenk = "bg-danger";

        return `
            <tr>
                <td class="fw-semibold">${temiz(d.parcaAdi)}</td>
                <td>${temiz(d.kategori)}</td>
                <td><span class="badge ${rozetRenk}">${temiz(d.parcaDurumu)}</span></td>
                <td>${d.boyaMikron} µm</td>
                <td>${temiz(d.inceleyenUsta)} <small class="text-muted">(${temiz(d.uzmanlikAlani)})</small></td>
                <td>${temiz(d.ustaNotu)}</td>
            </tr>`;
    }).join("");
}

// Silinen Araçlar Arşiv tablosunu yükle (/api/arsiv)
async function arsiviYukle() {
    const yanit = await fetch("/api/arsiv");
    if (!yanit.ok) return;
    const liste = await yanit.json();

    const tbody = document.getElementById("tabloArsiv");
    if (liste.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" class="text-center text-muted py-3">Henüz silinen araç yok. 2. sekmeden raporu olmayan bir aracı sildiğinizde otomatik buraya düşer.</td></tr>`;
        return;
    }

    tbody.innerHTML = liste.map(s => `
        <tr>
            <td>${s.arsivId}</td>
            <td>#${s.eskiAracId}</td>
            <td><span class="badge bg-secondary">${temiz(s.plaka)}</span></td>
            <td>${temiz(s.marka)} ${temiz(s.model)}</td>
            <td>${s.sonKm.toLocaleString("tr-TR")} KM</td>
            <td>${temiz(s.silinmeTarihi)}</td>
            <td><code>${temiz(s.silenKullanici)}</code></td>
        </tr>`).join("");
}

// ---------------------------------------------------------------------
// 2. FORM GÖNDERİMLERİ VE BUTON OLAYLARI
// ---------------------------------------------------------------------

// Ortak POST istek yardımcısı (Çift tıklamayı önler ve hataları yakalar)
async function postGonder(url, govde, formElemani) {
    const buton = formElemani ? formElemani.querySelector('button[type="submit"]') : null;
    if (buton) buton.disabled = true;

    try {
        const yanit = await fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(govde)
        });
        const sonuc = await yanit.json();

        if (!yanit.ok) {
            mesajGoster(sonuc.hata || "İşlem başarısız oldu.", true);
            return false;
        }
        mesajGoster(sonuc.mesaj || "İşlem tamamlandı.", false);
        return true;
    } finally {
        if (buton) buton.disabled = false;
    }
}

document.addEventListener("DOMContentLoaded", () => {
    tumVerileriYukle();

    // Paket değişince ücreti otomatik doldur
    document.getElementById("raporPaketId").addEventListener("change", (e) => {
        const secilen = paketListesi.find(p => p.paketId === Number(e.target.value));
        if (secilen) document.getElementById("raporTutar").value = secilen.ucret;
    });

    // Araç değişince mevcut KM'sini kutuya hazır getir
    document.getElementById("raporAracId").addEventListener("change", (e) => {
        const secilen = aracListesi.find(a => a.aracId === Number(e.target.value));
        if (secilen) document.getElementById("raporGelisKm").value = secilen.mevcutKm;
    });

    // Paket ve araç değişince Transaction formundaki KM ve tutarı da güncelle
    document.getElementById("txPaketId").addEventListener("change", (e) => {
        const secilen = paketListesi.find(p => p.paketId === Number(e.target.value));
        if (secilen) document.getElementById("txTutar").value = secilen.ucret;
    });

    document.getElementById("txAracId").addEventListener("change", (e) => {
        const secilen = aracListesi.find(a => a.aracId === Number(e.target.value));
        if (secilen) document.getElementById("txGelisKm").value = secilen.mevcutKm;
    });

    // Form 5: Transaction Testi (COMMIT / ROLLBACK)
    document.getElementById("formTransaction").addEventListener("submit", async (e) => {
        e.preventDefault();
        const buton = e.target.querySelector('button[type="submit"]');
        buton.disabled = true;

        try {
            const yanit = await fetch("/api/rapor-transaction", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    aracId: Number(document.getElementById("txAracId").value),
                    paketId: Number(document.getElementById("txPaketId").value),
                    gelisKm: Number(document.getElementById("txGelisKm").value),
                    toplamTutar: Number(document.getElementById("txTutar").value),
                    genelNot: "Frontend Transaction Testi",
                    parca1Id: Number(document.getElementById("txParca1Id").value),
                    teknisyen1Id: Number(document.getElementById("txTeknisyen1Id").value),
                    durum1: document.getElementById("txDurum1").value,
                    mikron1: Number(document.getElementById("txMikron1").value),
                    parca2Id: Number(document.getElementById("txParca2Id").value),
                    teknisyen2Id: Number(document.getElementById("txTeknisyen2Id").value),
                    durum2: document.getElementById("txDurum2").value,
                    mikron2: Number(document.getElementById("txMikron2").value)
                })
            });
            const sonuc = await yanit.json();
            const liste = document.getElementById("txAdimListesi");
            const renk = yanit.ok ? "list-group-item-success" : "list-group-item-danger";

            liste.innerHTML = (sonuc.adimlar || [])
                .map(adim => `<li class="list-group-item ${renk}">${temiz(adim)}</li>`)
                .join("");

            if (!yanit.ok) {
                mesajGoster(sonuc.hata || "Transaction geri alındı.", true);
                return;
            }
            mesajGoster(sonuc.mesaj, false);
            await Promise.all([raporOzetiniYukle(), araclariYukle()]);
        } finally {
            buton.disabled = false;
        }
    });

    // Tek tıkla SQL (01-06) kurulum butonu
    document.getElementById("btnSqlKurulum").addEventListener("click", async () => {
        const basarili = await postGonder("/api/kurulum", {}, null);
        if (basarili) await tumVerileriYukle();
    });

    // Form 1: Yeni Ekspertiz Raporu (sp_yeni_ekspertiz_kaydi + KM Trigger)
    document.getElementById("formYeniRapor").addEventListener("submit", async (e) => {
        e.preventDefault();
        const basarili = await postGonder("/api/raporlar", {
            aracId: Number(document.getElementById("raporAracId").value),
            paketId: Number(document.getElementById("raporPaketId").value),
            gelisKm: Number(document.getElementById("raporGelisKm").value),
            toplamTutar: Number(document.getElementById("raporTutar").value),
            genelNot: document.getElementById("raporGenelNot").value
        }, e.target);

        if (basarili) {
            document.getElementById("raporGenelNot").value = "";
            await Promise.all([raporOzetiniYukle(), araclariYukle()]);
        }
    });

    // Form 2: Parça Ekspertiz Detayı Ekle (sp_parca_ekspertiz_isle - 3'lü İlişki)
    document.getElementById("formParcaDetay").addEventListener("submit", async (e) => {
        e.preventDefault();
        const raporId = Number(document.getElementById("detayRaporId").value);
        const basarili = await postGonder("/api/rapor-detay", {
            raporId: raporId,
            parcaId: Number(document.getElementById("detayParcaId").value),
            teknisyenId: Number(document.getElementById("detayTeknisyenId").value),
            durum: document.getElementById("detayDurum").value,
            boyaMikron: Number(document.getElementById("detayMikron").value),
            ustaNotu: document.getElementById("detayUstaNotu").value
        }, e.target);

        if (basarili) {
            document.getElementById("detayUstaNotu").value = "";
            const plakaEtiket = document.getElementById("seciliRaporEtiketi").textContent;
            const plaka = plakaEtiket.match(/\((.+)\)/)?.[1] || "";
            await raporKarnesiniAc(raporId, plaka);
        }
    });

    // Müşteri formunu ekleme/güncelleme modundan sıfırlama yardımcısı
    function musteriFormuSifirla() {
        document.getElementById("formYeniMusteri").reset();
        document.getElementById("duzenlenenMusteriId").value = "";
        document.getElementById("formMusteriBaslik").textContent = "Yeni Müşteri Ekle";
        document.getElementById("btnMusteriKaydet").textContent = "Müşteriyi Kaydet";
        document.getElementById("btnMusteriIptal").hidden = true;
    }

    document.getElementById("btnMusteriIptal").addEventListener("click", musteriFormuSifirla);

    // Form 3: Yeni Müşteri Ekle veya Mevcut Müşteriyi Güncelle (POST / PUT)
    document.getElementById("formYeniMusteri").addEventListener("submit", async (e) => {
        e.preventDefault();
        const duzenlenenId = document.getElementById("duzenlenenMusteriId").value;
        const govde = {
            ad: document.getElementById("musAd").value.trim(),
            soyad: document.getElementById("musSoyad").value.trim(),
            telefon: document.getElementById("musTelefon").value.trim(),
            email: document.getElementById("musEmail").value.trim() || null,
            adres: document.getElementById("musAdres").value.trim() || null
        };

        let basarili = false;
        if (duzenlenenId) {
            const buton = document.getElementById("btnMusteriKaydet");
            buton.disabled = true;
            try {
                const yanit = await fetch(`/api/musteriler/${duzenlenenId}`, {
                    method: "PUT",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify(govde)
                });
                const sonuc = await yanit.json();
                if (!yanit.ok) {
                    mesajGoster(sonuc.hata || "Müşteri güncellenemedi.", true);
                } else {
                    mesajGoster(sonuc.mesaj, false);
                    basarili = true;
                }
            } finally {
                buton.disabled = false;
            }
        } else {
            basarili = await postGonder("/api/musteriler", govde, e.target);
        }

        if (basarili) {
            musteriFormuSifirla();
            await Promise.all([musterileriYukle(), araclariYukle(), raporOzetiniYukle()]);
        }
    });

    // Form 4: Yeni Araç Ekle
    document.getElementById("formYeniArac").addEventListener("submit", async (e) => {
        e.preventDefault();
        const basarili = await postGonder("/api/araclar", {
            musteriId: Number(document.getElementById("aracMusteriId").value),
            plaka: document.getElementById("aracPlaka").value.trim().toUpperCase(),
            marka: document.getElementById("aracMarka").value.trim(),
            model: document.getElementById("aracModel").value.trim(),
            modelYili: Number(document.getElementById("aracYil").value),
            yakitTuru: document.getElementById("aracYakit").value,
            vitesTuru: document.getElementById("aracVites").value,
            mevcutKm: Number(document.getElementById("aracKm").value)
        }, e.target);

        if (basarili) {
            document.getElementById("aracPlaka").value = "";
            document.getElementById("aracMarka").value = "";
            document.getElementById("aracModel").value = "";
            await araclariYukle();
        }
    });

    // Tablolardaki dinamik buton tıklamaları (Müşteri Düzenle, Karne Aç & Araç Sil)
    document.addEventListener("click", async (e) => {
        const duzenleBtn = e.target.closest(".btn-musteri-duzenle");
        if (duzenleBtn) {
            const musteri = musteriListesi.find(m => m.musteriId === Number(duzenleBtn.dataset.musteriId));
            if (!musteri) return;
            document.getElementById("duzenlenenMusteriId").value = musteri.musteriId;
            document.getElementById("musAd").value = musteri.ad;
            document.getElementById("musSoyad").value = musteri.soyad;
            document.getElementById("musTelefon").value = musteri.telefon;
            document.getElementById("musEmail").value = musteri.email;
            document.getElementById("musAdres").value = musteri.adres;
            document.getElementById("formMusteriBaslik").textContent = `Müşteri Güncelle (#${musteri.musteriId})`;
            document.getElementById("btnMusteriKaydet").textContent = "Güncelle";
            document.getElementById("btnMusteriIptal").hidden = false;
            document.getElementById("formYeniMusteri").scrollIntoView({ behavior: "smooth" });
            return;
        }

        const karneBtn = e.target.closest(".btn-karne-ac");
        if (karneBtn) {
            const raporId = Number(karneBtn.dataset.raporId);
            const plaka = karneBtn.dataset.plaka;
            await raporKarnesiniAc(raporId, plaka);
            document.getElementById("karneBolumu").scrollIntoView({ behavior: "smooth" });
            return;
        }

        const silBtn = e.target.closest(".btn-arac-sil");
        if (silBtn) {
            const aracId = Number(silBtn.dataset.aracId);
            const plaka = silBtn.dataset.plaka;
            if (!confirm(`${plaka} plakalı aracı silmek istediğinize emin misiniz? (Arşiv Trigger'ı çalışacaktır)`)) return;

            const yanit = await fetch(`/api/araclar/${aracId}`, { method: "DELETE" });
            const sonuc = await yanit.json();
            if (!yanit.ok) {
                mesajGoster(sonuc.hata || "Araç silinemedi.", true);
                return;
            }
            mesajGoster(sonuc.mesaj, false);
            await Promise.all([araclariYukle(), arsiviYukle()]);
        }
    });
});

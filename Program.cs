using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

// =====================================================================
// 1. BÖLÜM: UYGULAMAYI VE VERİTABANI BAĞLANTISINI HAZIRLAMA
// =====================================================================
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// wwwroot klasöründeki index.html dosyasını tarayıcıda otomatik açmak için:
app.UseDefaultFiles();
app.UseStaticFiles();

// appsettings.json dosyasındaki SQL Server bağlantı cümlesini okuyoruz
string baglantiCumlesi = builder.Configuration.GetConnectionString("SqlServerBaglantisi")!;

// SQL Server scriptlerindeki "GO" bloklarını ayırıp sırayla çalıştıran yardımcı fonksiyon
static async Task SqlDosyasiCalistir(SqlConnection conn, string sqlMetni)
{
    var bloklar = Regex.Split(sqlMetni, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
    foreach (var blok in bloklar)
    {
        string temizBlok = blok.Trim();
        if (string.IsNullOrEmpty(temizBlok)) continue;

        await using var cmd = new SqlCommand(temizBlok, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}


// =====================================================================
// 2. BÖLÜM: BAĞLANTI TESTİ VE SQL KURULUM YARDIMCISI
// =====================================================================

// Veritabanı bağlantısı çalışıyor mu kontrol eder
app.MapGet("/api/durum", async () =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();
        return Results.Ok(new { basarili = true, mesaj = "SQL Server bağlantısı aktif!" });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { basarili = false, hata = "SQL Server'a bağlanılamadı: " + ex.Message });
    }
});

// sql/ klasöründeki 1'den 6'ya kadar olan T-SQL dosyalarını sırayla çalıştırır
app.MapPost("/api/kurulum", async () =>
{
    try
    {
        // 1) Eğer arac_ekspertiz_db henüz yoksa master üzerinden oluştur
        var anaBaglanti = new SqlConnectionStringBuilder(baglantiCumlesi) { InitialCatalog = "master" }.ToString();
        await using (var sysConn = new SqlConnection(anaBaglanti))
        {
            await sysConn.OpenAsync();
            await using var kontrolCmd = new SqlCommand(
                "IF DB_ID(N'arac_ekspertiz_db') IS NULL CREATE DATABASE arac_ekspertiz_db;", sysConn);
            await kontrolCmd.ExecuteNonQueryAsync();
        }

        // 2) Tablo, Trigger, View, Prosedür ve Arşiv T-SQL dosyalarını sırayla çalıştır
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string[] dosyalar =
        {
            "01_tablolar_ve_iliskiler.sql",
            "03_triggerlar.sql",
            "04_views.sql",
            "05_prosedurler.sql",
            "06_arsivleme.sql"
        };

        foreach (var dosya in dosyalar)
        {
            string sqlYolu = Path.Combine(builder.Environment.ContentRootPath, "sql", dosya);
            string sqlMetni = await File.ReadAllTextAsync(sqlYolu);
            await SqlDosyasiCalistir(conn, sqlMetni);
        }

        // 3) Eğer Musteriler tablosu boşsa 02_ornek_veriler.sql dosyasını da yükle
        await using var sayacCmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Musteriler", conn);
        int musteriSayisi = Convert.ToInt32(await sayacCmd.ExecuteScalarAsync());
        if (musteriSayisi == 0)
        {
            string veriYolu = Path.Combine(builder.Environment.ContentRootPath, "sql", "02_ornek_veriler.sql");
            string veriMetni = await File.ReadAllTextAsync(veriYolu);
            await SqlDosyasiCalistir(conn, veriMetni);
        }

        return Results.Ok(new { mesaj = "sql/ içindeki 01-06 arası tüm SQL Server dosyaları başarıyla yüklendi!" });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { hata = ex.Message });
    }
});


// =====================================================================
// 3. BÖLÜM: TEMEL TABLOLAR (01_tablolar_ve_iliskiler.sql & 02_ornek_veriler.sql)
// =====================================================================

// Müşterileri listele
app.MapGet("/api/musteriler", async () =>
{
    var liste = new List<object>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT MusteriID, Ad, Soyad, Telefon, Email, Adres FROM dbo.Musteriler ORDER BY MusteriID", conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        liste.Add(new
        {
            musteriId = reader.GetInt32(0),
            ad = reader.GetString(1),
            soyad = reader.GetString(2),
            telefon = reader.GetString(3),
            email = reader.IsDBNull(4) ? "" : reader.GetString(4),
            adres = reader.IsDBNull(5) ? "" : reader.GetString(5)
        });
    }
    return Results.Ok(liste);
});

// Yeni müşteri ekle
app.MapPost("/api/musteriler", async (MusteriIstek veri) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string sql = @"INSERT INTO dbo.Musteriler (Ad, Soyad, Telefon, Email, Adres)
                       VALUES (@ad, @soyad, @tel, @email, @adres)";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ad", veri.Ad);
        cmd.Parameters.AddWithValue("@soyad", veri.Soyad);
        cmd.Parameters.AddWithValue("@tel", veri.Telefon);
        cmd.Parameters.AddWithValue("@email", (object?)veri.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@adres", (object?)veri.Adres ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
        return Results.Ok(new { mesaj = "Müşteri başarıyla eklendi." });
    }
    catch (SqlException ex)
    {
        if (ex.Number == 2627 || ex.Number == 2601)
            return Results.BadRequest(new { hata = "Bu telefon numarası zaten kayıtlı! (UNIQUE kısıtı çalıştı)" });
        return Results.BadRequest(new { hata = "Veritabanı Kısıt Hatası: " + ex.Message });
    }
});

// Mevcut müşteriyi güncelle (PUT)
app.MapPut("/api/musteriler/{id:int}", async (int id, MusteriIstek veri) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string sql = @"UPDATE dbo.Musteriler
                       SET Ad = @ad, Soyad = @soyad, Telefon = @tel, Email = @email, Adres = @adres
                       WHERE MusteriID = @id";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@ad", veri.Ad);
        cmd.Parameters.AddWithValue("@soyad", veri.Soyad);
        cmd.Parameters.AddWithValue("@tel", veri.Telefon);
        cmd.Parameters.AddWithValue("@email", (object?)veri.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@adres", (object?)veri.Adres ?? DBNull.Value);

        int etkilenen = await cmd.ExecuteNonQueryAsync();
        if (etkilenen == 0)
            return Results.NotFound(new { hata = "Güncellenecek müşteri bulunamadı." });

        return Results.Ok(new { mesaj = "Müşteri bilgileri başarıyla güncellendi." });
    }
    catch (SqlException ex)
    {
        if (ex.Number == 2627 || ex.Number == 2601)
            return Results.BadRequest(new { hata = "Bu telefon numarası başka bir müşteride kayıtlı! (UNIQUE kısıtı çalıştı)" });
        return Results.BadRequest(new { hata = "Veritabanı Kısıt Hatası: " + ex.Message });
    }
});

// Araçları müşteri adıyla birlikte listele (1:N İlişki)
app.MapGet("/api/araclar", async () =>
{
    var liste = new List<object>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    string sql = @"SELECT a.AracID, a.MusteriID, m.Ad + N' ' + m.Soyad AS MusteriAdSoyad,
                          a.Plaka, a.Marka, a.Model, a.ModelYili, a.YakitTuru, a.VitesTuru, a.MevcutKM
                   FROM dbo.Araclar a
                   INNER JOIN dbo.Musteriler m ON a.MusteriID = m.MusteriID
                   ORDER BY a.AracID";

    await using var cmd = new SqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        liste.Add(new
        {
            aracId = reader.GetInt32(0),
            musteriId = reader.GetInt32(1),
            musteriAdSoyad = reader.GetString(2),
            plaka = reader.GetString(3),
            marka = reader.GetString(4),
            model = reader.GetString(5),
            modelYili = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
            yakitTuru = reader.IsDBNull(7) ? "" : reader.GetString(7),
            vitesTuru = reader.IsDBNull(8) ? "" : reader.GetString(8),
            mevcutKm = reader.IsDBNull(9) ? 0 : reader.GetInt32(9)
        });
    }
    return Results.Ok(liste);
});

// Yeni araç ekle
app.MapPost("/api/araclar", async (AracIstek veri) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string sql = @"INSERT INTO dbo.Araclar (MusteriID, Plaka, Marka, Model, ModelYili, YakitTuru, VitesTuru, MevcutKM)
                       VALUES (@musteriId, @plaka, @marka, @model, @yil, @yakit, @vites, @km)";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@musteriId", veri.MusteriId);
        cmd.Parameters.AddWithValue("@plaka", veri.Plaka);
        cmd.Parameters.AddWithValue("@marka", veri.Marka);
        cmd.Parameters.AddWithValue("@model", veri.Model);
        cmd.Parameters.AddWithValue("@yil", veri.ModelYili);
        cmd.Parameters.AddWithValue("@yakit", veri.YakitTuru);
        cmd.Parameters.AddWithValue("@vites", veri.VitesTuru);
        cmd.Parameters.AddWithValue("@km", veri.MevcutKm);

        await cmd.ExecuteNonQueryAsync();
        return Results.Ok(new { mesaj = "Araç başarıyla eklendi." });
    }
    catch (SqlException ex)
    {
        if (ex.Number == 2627 || ex.Number == 2601)
            return Results.BadRequest(new { hata = "Bu plaka zaten kayıtlı! (UNIQUE kısıtı çalıştı)" });
        return Results.BadRequest(new { hata = "Veritabanı Kısıt Hatası: " + ex.Message });
    }
});

// Seçim kutuları (Dropdown) için Paketler, Parçalar ve Teknisyenler listeleri
app.MapGet("/api/sabit-veriler", async () =>
{
    var paketler = new List<object>();
    var parcalar = new List<object>();
    var teknisyenler = new List<object>();

    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    // Paketler
    await using (var cmd = new SqlCommand("SELECT PaketID, PaketAdi, Ucret, Aciklama FROM dbo.Paketler ORDER BY PaketID", conn))
    await using (var r = await cmd.ExecuteReaderAsync())
        while (await r.ReadAsync())
            paketler.Add(new { paketId = r.GetInt32(0), paketAdi = r.GetString(1), ucret = r.GetDecimal(2), aciklama = r.IsDBNull(3) ? "" : r.GetString(3) });

    // Parçalar
    await using (var cmd = new SqlCommand("SELECT ParcaID, ParcaAdi, Kategori FROM dbo.Parcalar ORDER BY ParcaID", conn))
    await using (var r = await cmd.ExecuteReaderAsync())
        while (await r.ReadAsync())
            parcalar.Add(new { parcaId = r.GetInt32(0), parcaAdi = r.GetString(1), kategori = r.GetString(2) });

    // Teknisyenler
    await using (var cmd = new SqlCommand("SELECT TeknisyenID, Ad, Soyad, UzmanlikAlani FROM dbo.Teknisyenler ORDER BY TeknisyenID", conn))
    await using (var r = await cmd.ExecuteReaderAsync())
        while (await r.ReadAsync())
            teknisyenler.Add(new { teknisyenId = r.GetInt32(0), adSoyad = r.GetString(1) + " " + r.GetString(2), uzmanlik = r.GetString(3) });

    return Results.Ok(new { paketler, parcalar, teknisyenler });
});


// =====================================================================
// 4. BÖLÜM: VIEW KULLANIMI (04_views.sql)
// =====================================================================

// 1. View: vw_ekspertiz_rapor_ozeti
app.MapGet("/api/rapor-ozeti", async () =>
{
    var liste = new List<object>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    string sql = @"SELECT RaporID, Tarih, MusteriAdSoyad, Telefon, Plaka,
                          AracBilgisi, GelisKM, PaketAdi, ToplamTutar, GenelNot
                   FROM dbo.vw_ekspertiz_rapor_ozeti
                   ORDER BY RaporID DESC";

    await using var cmd = new SqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        liste.Add(new
        {
            raporId = reader.GetInt32(0),
            tarih = reader.GetDateTime(1).ToString("dd.MM.yyyy HH:mm"),
            musteriAdSoyad = reader.GetString(2),
            telefon = reader.GetString(3),
            plaka = reader.GetString(4),
            aracBilgisi = reader.GetString(5),
            gelisKm = reader.GetInt32(6),
            paketAdi = reader.GetString(7),
            toplamTutar = reader.GetDecimal(8),
            genelNot = reader.IsDBNull(9) ? "" : reader.GetString(9)
        });
    }
    return Results.Ok(liste);
});

// 2. View: vw_arac_ekspertiz_detayli_karne (3'lü İlişki: Rapor + Parça + Teknisyen)
app.MapGet("/api/rapor-karne/{raporId:int}", async (int raporId) =>
{
    var liste = new List<object>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    string sql = @"SELECT RaporID, Plaka, ParcaAdi, Kategori, ParcaDurumu,
                          BoyaMikron, InceleyenUsta, UzmanlikAlani, UstaNotu
                   FROM dbo.vw_arac_ekspertiz_detayli_karne
                   WHERE RaporID = @raporId";

    await using var cmd = new SqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@raporId", raporId);
    await using var reader = await cmd.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        liste.Add(new
        {
            raporId = reader.GetInt32(0),
            plaka = reader.GetString(1),
            parcaAdi = reader.GetString(2),
            kategori = reader.GetString(3),
            parcaDurumu = reader.GetString(4),
            boyaMikron = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
            inceleyenUsta = reader.GetString(6),
            uzmanlikAlani = reader.GetString(7),
            ustaNotu = reader.IsDBNull(8) ? "" : reader.GetString(8)
        });
    }
    return Results.Ok(liste);
});


// =====================================================================
// 5. BÖLÜM: PROSEDÜRLER & KM TRIGGER KONTROLÜ (03_triggerlar.sql & 05_prosedurler.sql)
// =====================================================================

// 1. Prosedür: Yeni ekspertiz raporu oluştur (sp_yeni_ekspertiz_kaydi)
app.MapPost("/api/raporlar", async (RaporIstek veri) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string sql = @"EXEC dbo.sp_yeni_ekspertiz_kaydi
                           @p_arac_id = @aracId,
                           @p_paket_id = @paketId,
                           @p_gelis_km = @gelisKm,
                           @p_toplam_tutar = @tutar,
                           @p_genel_not = @not";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@aracId", veri.AracId);
        cmd.Parameters.AddWithValue("@paketId", veri.PaketId);
        cmd.Parameters.AddWithValue("@gelisKm", veri.GelisKm);
        cmd.Parameters.AddWithValue("@tutar", veri.ToplamTutar);
        cmd.Parameters.AddWithValue("@not", (object?)veri.GenelNot ?? "");

        await cmd.ExecuteNonQueryAsync();
        return Results.Ok(new { mesaj = "Yeni ekspertiz raporu başarıyla oluşturuldu ve araç KM'si güncellendi!" });
    }
    catch (SqlException ex)
    {
        return Results.BadRequest(new { hata = ex.Message });
    }
});

// 2. Prosedür: 3'lü ilişki parça detayı ekle (sp_parca_ekspertiz_isle)
app.MapPost("/api/rapor-detay", async (RaporDetayIstek veri) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        string sql = @"EXEC dbo.sp_parca_ekspertiz_isle
                           @p_rapor_id = @raporId,
                           @p_parca_id = @parcaId,
                           @p_teknisyen_id = @teknisyenId,
                           @p_durum = @durum,
                           @p_boya_mikron = @mikron,
                           @p_usta_notu = @not";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@raporId", veri.RaporId);
        cmd.Parameters.AddWithValue("@parcaId", veri.ParcaId);
        cmd.Parameters.AddWithValue("@teknisyenId", veri.TeknisyenId);
        cmd.Parameters.AddWithValue("@durum", veri.Durum);
        cmd.Parameters.AddWithValue("@mikron", veri.BoyaMikron);
        cmd.Parameters.AddWithValue("@not", (object?)veri.UstaNotu ?? "");

        await cmd.ExecuteNonQueryAsync();
        return Results.Ok(new { mesaj = "Parça inceleme detayı (3'lü ilişki) başarıyla eklendi!" });
    }
    catch (SqlException ex)
    {
        if (ex.Number == 2627 || ex.Number == 2601)
            return Results.BadRequest(new { hata = "Bu raporda seçilen parça zaten incelenmiş! (UNIQUE kısıtı çalıştı)" });

        return Results.BadRequest(new { hata = ex.Message });
    }
});


// =====================================================================
// 6. BÖLÜM: TRANSACTION YÖNETİMİ (COMMIT / ROLLBACK) (08_transaction_senaryolari.sql)
// =====================================================================

// Tek bir transaction içinde hem yeni rapor hem de 2 parça incelemesi ekler.
// Herhangi bir adımda hata olursa (ör. düşük KM veya aynı parçanın 2 kez seçilmesi)
// ROLLBACK çalışır; yarım rapor oluşmaz ve araç KM'si değişmez.
app.MapPost("/api/rapor-transaction", async (TransactionRaporIstek veri) =>
{
    var adimlar = new List<string>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();
    await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();
    adimlar.Add("BEGIN TRANSACTION başlatıldı.");

    try
    {
        // 1. Adım: Ana raporu ekle ve SCOPE_IDENTITY() ile yeni RaporID al
        // (Raporlar üzerinde AFTER INSERT trigger olduğu için SCOPE_IDENTITY kullanıyoruz)
        string raporSql = @"INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
                            VALUES (@aracId, @paketId, @gelisKm, @tutar, @not);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        int yeniRaporId;
        await using (var cmd = new SqlCommand(raporSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("@aracId", veri.AracId);
            cmd.Parameters.AddWithValue("@paketId", veri.PaketId);
            cmd.Parameters.AddWithValue("@gelisKm", veri.GelisKm);
            cmd.Parameters.AddWithValue("@tutar", veri.ToplamTutar);
            cmd.Parameters.AddWithValue("@not", (object?)veri.GenelNot ?? "Transaction testi");
            yeniRaporId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }
        adimlar.Add($"1. Adım OK: Rapor #{yeniRaporId} eklendi ve araç KM geçici olarak {veri.GelisKm} yapıldı.");

        // 2. Adım: 1. parça incelemesini ekle
        string detaySql = @"INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
                            VALUES (@raporId, @parcaId, @teknisyenId, @durum, @mikron, @not)";

        await using (var cmd1 = new SqlCommand(detaySql, conn, tx))
        {
            cmd1.Parameters.AddWithValue("@raporId", yeniRaporId);
            cmd1.Parameters.AddWithValue("@parcaId", veri.Parca1Id);
            cmd1.Parameters.AddWithValue("@teknisyenId", veri.Teknisyen1Id);
            cmd1.Parameters.AddWithValue("@durum", veri.Durum1);
            cmd1.Parameters.AddWithValue("@mikron", veri.Mikron1);
            cmd1.Parameters.AddWithValue("@not", "Transaction 1. parça");
            await cmd1.ExecuteNonQueryAsync();
        }
        adimlar.Add($"2. Adım OK: 1. parça (Parça ID: {veri.Parca1Id}) eklendi.");

        // 3. Adım: 2. parça incelemesini ekle (Aynı parça seçildiyse UNIQUE hatası verir!)
        await using (var cmd2 = new SqlCommand(detaySql, conn, tx))
        {
            cmd2.Parameters.AddWithValue("@raporId", yeniRaporId);
            cmd2.Parameters.AddWithValue("@parcaId", veri.Parca2Id);
            cmd2.Parameters.AddWithValue("@teknisyenId", veri.Teknisyen2Id);
            cmd2.Parameters.AddWithValue("@durum", veri.Durum2);
            cmd2.Parameters.AddWithValue("@mikron", veri.Mikron2);
            cmd2.Parameters.AddWithValue("@not", "Transaction 2. parça");
            await cmd2.ExecuteNonQueryAsync();
        }
        adimlar.Add($"3. Adım OK: 2. parça (Parça ID: {veri.Parca2Id}) eklendi.");

        // Tüm adımlar hatasız bitti -> Kalıcı yap
        await tx.CommitAsync();
        adimlar.Add("COMMIT TRANSACTION yapıldı: Tüm değişiklikler kalıcı olarak kaydedildi.");

        return Results.Ok(new
        {
            mesaj = $"Transaction başarılı (COMMIT)! Rapor #{yeniRaporId} ve 2 parça kaydı birlikte eklendi.",
            raporId = yeniRaporId,
            adimlar
        });
    }
    catch (SqlException ex)
    {
        // Trigger zaten ROLLBACK yaptıysa tx.Connection null olur; değilse biz geri alıyoruz
        if (tx.Connection != null)
        {
            await tx.RollbackAsync();
        }

        string aciklama = (ex.Number == 2627 || ex.Number == 2601)
            ? "Aynı raporda aynı parça ikinci kez eklendi (UNIQUE kısıtı hatası)."
            : ex.Message;

        adimlar.Add(aciklama.StartsWith("HATA:") ? aciklama : $"HATA: {aciklama}");
        adimlar.Add("ROLLBACK TRANSACTION yapıldı: Rapor, 1. parça ve KM güncellemesi tamamen geri alındı!");

        return Results.BadRequest(new
        {
            hata = $"Transaction geri alındı (ROLLBACK)! Sebep: {aciklama}",
            adimlar
        });
    }
});


// =====================================================================
// 7. BÖLÜM: SİLME VE OTOMATİK ARŞİV TRIGGER'I (06_arsivleme.sql)
// =====================================================================

// Aracı sil (Silindiği anda trg_arac_silme_arsivle trigger'ı kaydı otomatik SilinenAraclarArsivi'ne yedekler)
app.MapDelete("/api/araclar/{id:int}", async (int id) =>
{
    try
    {
        await using var conn = new SqlConnection(baglantiCumlesi);
        await conn.OpenAsync();

        await using var cmd = new SqlCommand("DELETE FROM dbo.Araclar WHERE AracID = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();

        return Results.Ok(new { mesaj = "Araç silindi ve Trigger tarafından otomatik olarak Arşiv tablosuna yedeklendi!" });
    }
    catch (SqlException ex)
    {
        if (ex.Number == 547)
            return Results.BadRequest(new { hata = "Bu araca ait ekspertiz raporu bulunduğu için silinemez! (Foreign Key kısıtı korudu). Raporu olmayan bir aracı silebilirsiniz." });

        return Results.BadRequest(new { hata = ex.Message });
    }
});

// Silinen Araçlar Arşiv tablosunu listele
app.MapGet("/api/arsiv", async () =>
{
    var liste = new List<object>();
    await using var conn = new SqlConnection(baglantiCumlesi);
    await conn.OpenAsync();

    string sql = @"SELECT ArsivID, EskiAracID, Plaka, Marka, Model, SonKM, SilinmeTarihi, SilenKullanici
                   FROM dbo.SilinenAraclarArsivi
                   ORDER BY ArsivID DESC";

    await using var cmd = new SqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        liste.Add(new
        {
            arsivId = reader.GetInt32(0),
            eskiAracId = reader.GetInt32(1),
            plaka = reader.GetString(2),
            marka = reader.GetString(3),
            model = reader.GetString(4),
            sonKm = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
            silinmeTarihi = reader.GetDateTime(6).ToString("dd.MM.yyyy HH:mm"),
            silenKullanici = reader.GetString(7)
        });
    }
    return Results.Ok(liste);
});


// =====================================================================
// 8. BÖLÜM: SUNUCUYU BAŞLATMA VE İSTEK MODELLERİ (DTO)
// =====================================================================
app.Run();

// Ön yüzden (HTML formundan) gelen JSON verilerini karşılayan sade veri kalıpları:
record MusteriIstek(string Ad, string Soyad, string Telefon, string? Email, string? Adres);
record AracIstek(int MusteriId, string Plaka, string Marka, string Model, int ModelYili, string YakitTuru, string VitesTuru, int MevcutKm);
record RaporIstek(int AracId, int PaketId, int GelisKm, decimal ToplamTutar, string? GenelNot);
record RaporDetayIstek(int RaporId, int ParcaId, int TeknisyenId, string Durum, int BoyaMikron, string? UstaNotu);
record TransactionRaporIstek(
    int AracId,
    int PaketId,
    int GelisKm,
    decimal ToplamTutar,
    string? GenelNot,
    int Parca1Id,
    int Teknisyen1Id,
    string Durum1,
    int Mikron1,
    int Parca2Id,
    int Teknisyen2Id,
    string Durum2,
    int Mikron2
);

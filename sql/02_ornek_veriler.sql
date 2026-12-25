-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 02_ornek_veriler.sql
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- 1. Musteriler Ekleme
INSERT INTO dbo.Musteriler (Ad, Soyad, Telefon, Email, Adres) VALUES
(N'Ahmet', N'Yilmaz', '05321112233', N'ahmet.yilmaz@email.com', N'Malatya Merkez'),
(N'Mehmet', N'Kaya', '05442223344', N'mehmet.kaya@email.com', N'Battalgazi / Malatya'),
(N'Ayse', N'Demir', '05553334455', N'ayse.demir@email.com', N'Yesilyurt / Malatya'),
(N'Fatma', N'Celik', '05054445566', N'fatma.celik@email.com', N'Elazig Merkez'),
(N'Ali', N'Ozturk', '05335556677', N'ali.ozturk@email.com', N'Keban / Elazig');
GO

-- 2. Paketler Ekleme
INSERT INTO dbo.Paketler (PaketAdi, Ucret, Aciklama) VALUES
(N'Standart Paket', 7000.00, N'Temel motor ve kaporta kontrolü'),
(N'Full Ekspertiz', 10000.00, N'Motor, mekanik, kaporta, boya mikron ve alt takım kontrolü'),
(N'VIP Ekspertiz', 14000.00, N'Full paket + yol testi, conta kacak ve beyin/OBD teşhis');
GO

-- 3. Parcalar Kataloğu Ekleme
INSERT INTO dbo.Parcalar (ParcaAdi, Kategori) VALUES
(N'Motor Blogu', N'Mekanik'),
(N'Sanziman', N'Mekanik'),
(N'On Fren Sistemi', N'Mekanik'),
(N'Kaput', N'Kaporta'),
(N'Tavan', N'Kaporta'),
(N'Sol On Camurluk', N'Kaporta'),
(N'Sag On Kapi', N'Kaporta'),
(N'Bagaj Kapagi', N'Kaporta'),
(N'OBD Beyin Testi', N'Elektronik');
GO

-- 4. Teknisyenler Ekleme
INSERT INTO dbo.Teknisyenler (Ad, Soyad, UzmanlikAlani) VALUES
(N'Murat', N'Usta', N'Kaporta-Boya'),
(N'Hasan', N'Usta', N'Motor-Mekanik'),
(N'Emre', N'Tekniker', N'Elektronik');
GO

-- 5. Araclar Ekleme (MusteriID ile bağlı)
INSERT INTO dbo.Araclar (MusteriID, Plaka, Marka, Model, ModelYili, YakitTuru, VitesTuru, MevcutKM) VALUES
(1, N'44 AA 101', N'Ford', N'Focus', 2017, N'Dizel', N'Manuel', 145000),
(2, N'44 BB 202', N'Renault', N'Megane', 2020, N'Benzin', N'Otomatik', 78000),
(3, N'23 EA 303', N'Volkswagen', N'Golf', 2015, N'Dizel', N'Otomatik', 192000),
(4, N'34 CC 404', N'Fiat', N'Egea', 2021, N'Dizel', N'Manuel', 65000);
GO

-- 6. Raporlar Ekleme (AracID ve PaketID ile bağlı)
INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot) VALUES
(1, 2, 145000, 10000.00, N'Araç genel kondisyonu yaşına göre normal, periyodik bakım önerilir.'),
(2, 3, 78000, 14000.00, N'Elektronik sistemler ve yürüyen aksam kusursuz.');
GO

-- 7. RaporDetay (3'LÜ İLİŞKİ: RaporID + ParcaID + TeknisyenID)
-- Rapor 1 (Ford Focus) İnceleme Detayları
INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu) VALUES
(1, 4, 1, N'Boyali', 230, N'Macunlu yüzeysel boya tespit edildi'),
(1, 5, 1, N'Orijinal', 115, N'Fabrika çıkış boya değeri'),
(1, 6, 1, N'Degisen', 90, N'Cıvatalar sökülmüş, parça değiştirilmiş'),
(1, 1, 2, N'Orijinal', 0, N'Yağ kaçağı yok, kompresyon testi başarılı'),
(1, 3, 2, N'Orijinal', 0, N'Ön balatalar %70 seviyesinde');

-- Rapor 2 (Renault Megane) İnceleme Detayları
INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu) VALUES
(2, 4, 1, N'Orijinal', 110, N'Hatasız orijinal parça'),
(2, 5, 1, N'Orijinal', 105, N'Hatasız'),
(2, 9, 3, N'Orijinal', 0, N'Arıza kodu bulunamadı, tüm sensörler aktif');
GO

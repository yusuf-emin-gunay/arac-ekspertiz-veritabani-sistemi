-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 01_tablolar_ve_iliskiler.sql
-- AÇIKLAMA: Veritabanı, Tablolar, Kısıtlar ve 3'lü İlişki (MS SQL Server)
-- ====================================================================

IF DB_ID(N'arac_ekspertiz_db') IS NULL
BEGIN
    CREATE DATABASE arac_ekspertiz_db;
END;
GO

USE arac_ekspertiz_db;
GO

-- 1. Musteriler Tablosu
IF OBJECT_ID(N'dbo.Musteriler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Musteriler (
        MusteriID INT IDENTITY(1,1) PRIMARY KEY,
        Ad NVARCHAR(50) NOT NULL,
        Soyad NVARCHAR(50) NOT NULL,
        Telefon VARCHAR(15) NOT NULL UNIQUE,
        Email NVARCHAR(100) NULL,
        Adres NVARCHAR(MAX) NULL
    );
END;
GO

-- 2. Araclar Tablosu (Musteri ile 1:N İlişkili)
IF OBJECT_ID(N'dbo.Araclar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Araclar (
        AracID INT IDENTITY(1,1) PRIMARY KEY,
        MusteriID INT NOT NULL,
        Plaka NVARCHAR(15) NOT NULL UNIQUE,
        Marka NVARCHAR(50) NOT NULL,
        Model NVARCHAR(50) NOT NULL,
        ModelYili INT NULL CHECK (ModelYili >= 1990),
        YakitTuru NVARCHAR(20) NULL,
        VitesTuru NVARCHAR(20) NULL,
        MevcutKM INT NOT NULL DEFAULT 0 CHECK (MevcutKM >= 0),
        CONSTRAINT fk_arac_musteri FOREIGN KEY (MusteriID)
            REFERENCES dbo.Musteriler(MusteriID) ON DELETE CASCADE
    );
END;
GO

-- 3. Paketler Tablosu (Sabit Hizmet Paketleri)
IF OBJECT_ID(N'dbo.Paketler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Paketler (
        PaketID INT IDENTITY(1,1) PRIMARY KEY,
        PaketAdi NVARCHAR(50) NOT NULL,
        Ucret DECIMAL(10,2) NOT NULL CHECK (Ucret >= 0),
        Aciklama NVARCHAR(200) NULL
    );
END;
GO

-- 4. Parcalar Tablosu (Kontrol Noktaları Kataloğu)
IF OBJECT_ID(N'dbo.Parcalar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Parcalar (
        ParcaID INT IDENTITY(1,1) PRIMARY KEY,
        ParcaAdi NVARCHAR(50) NOT NULL,
        Kategori NVARCHAR(30) NOT NULL
            CONSTRAINT chk_parca_kategori CHECK (Kategori IN (N'Kaporta', N'Mekanik', N'Elektronik'))
    );
END;
GO

-- 5. Teknisyenler Tablosu (Ekspertizi Yapan Ustalar)
IF OBJECT_ID(N'dbo.Teknisyenler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Teknisyenler (
        TeknisyenID INT IDENTITY(1,1) PRIMARY KEY,
        Ad NVARCHAR(50) NOT NULL,
        Soyad NVARCHAR(50) NOT NULL,
        UzmanlikAlani NVARCHAR(50) NOT NULL -- 'Kaporta-Boya', 'Motor-Mekanik', 'Elektronik'
    );
END;
GO

-- 6. Raporlar Tablosu (Ana Ekspertiz Süreci)
-- Not: AracID üzerinde ON DELETE CASCADE yoktur; raporu olan araç silinemez.
IF OBJECT_ID(N'dbo.Raporlar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Raporlar (
        RaporID INT IDENTITY(1,1) PRIMARY KEY,
        AracID INT NOT NULL,
        PaketID INT NOT NULL,
        GelisKM INT NOT NULL CHECK (GelisKM >= 0),
        Tarih DATETIME2 NOT NULL DEFAULT GETDATE(),
        ToplamTutar DECIMAL(10,2) NOT NULL CHECK (ToplamTutar >= 0),
        GenelNot NVARCHAR(MAX) NULL,
        CONSTRAINT fk_rapor_arac FOREIGN KEY (AracID)
            REFERENCES dbo.Araclar(AracID),
        CONSTRAINT fk_rapor_paket FOREIGN KEY (PaketID)
            REFERENCES dbo.Paketler(PaketID)
    );
END;
GO

-- 7. RaporDetay Tablosu (3'LÜ İLİŞKİ: Rapor + Parca + Teknisyen)
IF OBJECT_ID(N'dbo.RaporDetay', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RaporDetay (
        DetayID INT IDENTITY(1,1) PRIMARY KEY,
        RaporID INT NOT NULL,
        ParcaID INT NOT NULL,
        TeknisyenID INT NOT NULL,
        Durum NVARCHAR(30) NOT NULL
            CONSTRAINT chk_rapor_detay_durum CHECK (Durum IN (N'Orijinal', N'Boyali', N'Degisen')),
        BoyaMikron INT NULL CHECK (BoyaMikron >= 0),
        UstaNotu NVARCHAR(200) NULL,
        CONSTRAINT fk_detay_rapor FOREIGN KEY (RaporID)
            REFERENCES dbo.Raporlar(RaporID) ON DELETE CASCADE,
        CONSTRAINT fk_detay_parca FOREIGN KEY (ParcaID)
            REFERENCES dbo.Parcalar(ParcaID),
        CONSTRAINT fk_detay_teknisyen FOREIGN KEY (TeknisyenID)
            REFERENCES dbo.Teknisyenler(TeknisyenID),
        CONSTRAINT uq_rapor_parca UNIQUE (RaporID, ParcaID)
    );
END;
GO

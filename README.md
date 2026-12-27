# İkinci El Araç Ekspertiz Veritabanı Sistemi

BMÜ329 Veri Tabanı Sistemleri dönem projesi — **MS SQL Server (T-SQL)** + **ASP.NET Core Minimal API (.NET 8)** + **HTML5 / Bootstrap 5 / Vanilla JS (`fetch()`)**.

## Klasör Yapısı
- `sql/` — MS SQL Server (T-SQL) scriptleri (`01`–`08`)
- `Program.cs` — ASP.NET Core Minimal API uç noktaları (`Microsoft.Data.SqlClient`, saf parametreli T-SQL)
- `wwwroot/index.html`, `wwwroot/app.js` — 4 sekmeli sade web arayüzü
- `appsettings.json` — SQL Server bağlantı cümlesi (Windows Authentication)

## Windows'ta Çalıştırma (Docker Gerekmez)
1. **Gereksinimler:** SQL Server (veya SQL Server Express) ve .NET 8 SDK kurulu olmalıdır.
2. **Bağlantı kontrolü (`appsettings.json`):**
   - Varsayılan instance için:
     `"Server=localhost;Database=arac_ekspertiz_db;Trusted_Connection=True;TrustServerCertificate=True;"`
   - **SQL Server Express** kullanıyorsanız `Server=localhost\\SQLEXPRESS;` olarak değiştirin.
   - SQL kullanıcı adı/şifre ile bağlanıyorsanız:
     `"Server=localhost;Database=arac_ekspertiz_db;User Id=sa;Password=SIFRENIZ;TrustServerCertificate=True;"`
3. **Uygulamayı başlat:**
   ```powershell
   dotnet run --urls http://localhost:5050
   ```
4. Tarayıcıda **`http://localhost:5050`** adresini açın.
   - Veritabanı henüz kurulmadıysa sağ üstteki **"SQL Dosyalarını (01-06) Yükle"** butonuna 1 kez tıklayın.
   - Sağ üstte yeşil **"SQL Server Bağlı"** rozeti göründüğünde tüm sekmeler (Raporlar & 3'lü Karne, Müşteriler & Araçlar, Silinen Araçlar Arşivi, Transaction Testi) kullanıma hazırdır.

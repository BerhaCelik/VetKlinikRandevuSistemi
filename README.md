# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci No: B241210099
- Ad Soyad: Berha Çelik
- Ders Grubu: 1. Öğretim/B
- GitHub: https://github.com/BerhaCelik/VetKlinikRandevuSistemi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi 2026-2027 Güz dönemi Web Programlama dersi proje ödevi kapsamında geliştirilmektedir.
ASP.NET Core MVC (.NET 10) ile veteriner kliniklerinin hizmetlerini, hekimlerini,
evcil hayvan muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yöneten bir web uygulamasıdır.
Uygulama ayrıca REST API ve bir yapay zekâ asistanının çağırabileceği MCP sunucusu sunacaktır.

## Planlanan Özellikler

- Klinik, hizmet ve veteriner hekim yönetimi
- Hayvan sahibi üyeliği, evcil hayvan ve aşı kayıtları
- Randevu alma, çakışma kontrolü ve onay mekanizması
- Rol bazlı yetkilendirme (Admin, Veteriner, Üye)
- LINQ tabanlı REST API (DTO ile)
- MCP sunucusu (en az 3 araç)

## Kullanılan Teknolojiler

ASP.NET Core MVC, C#, Entity Framework Core, ASP.NET Core Identity, SQL Server / PostgreSQL / SQLite,
ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

> Proje geliştirme aşamasındadır. Rapor bölümleri (ER diyagramı, ekran görüntüleri, API ve MCP dokümantasyonu) ilerleyen commit'lerde eklenecektir.

## Çalıştırma

dotnet run --project src/VetKlinik.Web

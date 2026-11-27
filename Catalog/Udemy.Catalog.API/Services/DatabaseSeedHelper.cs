using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Udemy.Catalog.API.Models;
using Udemy.Catalog.API.Options;

namespace Udemy.Catalog.API.Services
{
    public static class DatabaseSeedHelper
    {
        public const string KadirUserId = "d290f1ee-6c54-4b01-90e6-d701748f0851";
        public const string KadirUserName = "Kadir Yılmaz";

        public static async Task SeedDatabaseAsync(IServiceProvider serviceProvider)
        {
            var options = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var client = new MongoClient(options.ConnectionString);
            var database = client.GetDatabase(options.DatabaseName);
            var categoryCollection = database.GetCollection<Category>(options.CategoryCollectionName);
            var courseCollection = database.GetCollection<Course>(options.CourseCollectionName);

            // 1. 3 Seviyeli Varsayılan Kategori Ağacını Kontrol Et ve Ekle (İdempotent)
            var allCategories = await categoryCollection.Find(_ => true).ToListAsync();

            var defaultTree = new Dictionary<string, Dictionary<string, string[]>>
            {
                ["Yazılım"] = new()
                {
                    ["Web Geliştirme"] = new[] { "React & Next.js", "ASP.NET Core", "JavaScript", "HTML & CSS" },
                    ["Mobil Uygulama"] = new[] { "Flutter", "React Native", "Swift & iOS", "Kotlin & Android" },
                    ["Veri Bilimi ve Yapay Zeka"] = new[] { "Python", "Makine Öğrenmesi", "Yapay Zeka (AI)", "SQL & Veri Tabanı" },
                    ["Ağ, Güvenlik ve DevOps"] = new[] { "Docker", "Kubernetes", "Siber Güvenlik", "Etik Hackleme" }
                },
                ["İşletme"] = new()
                {
                    ["Girişimcilik"] = new[] { "Start-up Kurma", "İş Planı Hazırlama", "E-Ticaret" },
                    ["Proje Yönetimi"] = new[] { "Agile & Scrum", "PMP Hazırlık", "Kanban" },
                    ["Yönetim ve Strateji"] = new[] { "Liderlik", "İş Stratejisi", "Operasyon Yönetimi" }
                },
                ["Finans ve Muhasebe"] = new()
                {
                    ["Yatırım ve Borsa"] = new[] { "Borsa ve Hisse Senedi", "Teknik Analiz", "Kripto Varlıklar" },
                    ["Muhasebe ve Vergi"] = new[] { "Genel Muhasebe", "Finansal Tablolar", "Şirket Değerleme" }
                },
                ["Ofiste Verimlilik"] = new()
                {
                    ["Microsoft Office"] = new[] { "İleri Düzey Excel", "Power BI", "PowerPoint" },
                    ["Verimlilik Araçları"] = new[] { "Notion", "Zaman Yönetimi", "Yapay Zeka Araçları" }
                },
                ["Kişisel Gelişim"] = new()
                {
                    ["İletişim ve Liderlik"] = new[] { "Etkili İletişim", "Beden Dili", "İkna Psikolojisi" },
                    ["Kariyer ve Odaklanma"] = new[] { "Hızlı Okuma", "Stres Yönetimi", "Mülakat Teknikleri" }
                },
                ["Tasarım"] = new()
                {
                    ["Web ve UI/UX Tasarım"] = new[] { "Figma", "UI/UX Tasarımı", "Prototipleme" },
                    ["Grafik ve 3D Tasarım"] = new[] { "Adobe Photoshop", "Illustrator", "Blender 3D" }
                },
                ["Pazarlama"] = new()
                {
                    ["Dijital Pazarlama"] = new[] { "SEO Uzmanlığı", "Google Ads", "Meta & Sosyal Medya" },
                    ["Marka ve İçerik"] = new[] { "İçerik Pazarlaması", "E-Posta Pazarlaması", "E-Ticaret Pazarlaması" }
                },
                ["Sağlık ve Fitness"] = new()
                {
                    ["Fitness ve Beslenme"] = new[] { "Evde Fitness", "Sporcu Beslenmesi", "Pilates" },
                    ["Zihin ve Yoga"] = new[] { "Yoga", "Meditasyon", "Nefes Teknikleri" }
                },
                ["Müzik"] = new()
                {
                    ["Enstrümanlar"] = new[] { "Gitar", "Piyano", "Keman" },
                    ["Müzik Prodüksiyon"] = new[] { "FL Studio", "Ableton Live", "Ses Mühendisliği" }
                }
            };

            foreach (var (rootName, subCategories) in defaultTree)
            {
                var rootCat = await EnsureCategoryAsync(categoryCollection, allCategories, rootName, null, showOnHome: true);
                foreach (var (subName, topics) in subCategories)
                {
                    var subCat = await EnsureCategoryAsync(categoryCollection, allCategories, subName, rootCat.Id, showOnHome: false);
                    foreach (var topicName in topics)
                    {
                        await EnsureCategoryAsync(categoryCollection, allCategories, topicName, subCat.Id, showOnHome: false);
                    }
                }
            }

            var categoryMap = allCategories
                .Where(c => string.IsNullOrEmpty(c.ParentId))
                .GroupBy(c => c.Name)
                .ToDictionary(g => g.Key, g => g.First().Id);

            // 2. Kursları Kontrol Et ve Ekle (Eğer kurs sayısı 0 ise)
            var courseCount = await courseCollection.CountDocumentsAsync(_ => true);
            if (courseCount == 0)
            {
                var seedCourses = new List<Course>
                {
                    // Yazılım (4 Kurs)
                    new Course
                    {
                        Name = "Sıfırdan İleri Seviyeye .NET 8 ve Microservices Mimarisi",
                        Description = "Modern yazılım dünyasında en çok aranan mimarilerden biri olan Mikroservis Mimarisi'ni .NET 8, RabbitMQ, Docker, IdentityServer, Ocelot Gateway, MongoDB, PostgreSQL, SQL Server ve Redis teknolojileri ile sıfırdan adım adım öğrenin.",
                        Price = 499.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "047ca832-a2db-4477-bf14-c67a3180deb3-python-full.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-20),
                        Feature = new Feature { Duration = 55 },
                        CategoryId = categoryMap.GetValueOrDefault("Yazılım")
                    },
                    new Course
                    {
                        Name = "Komple Python Geliştirici Kursu: Django, FastAPI ve Yapay Zeka",
                        Description = "Sıfırdan ileri seviyeye Python programlama, Django ve FastAPI ile RESTful API geliştirme, veri analizi ve popüler yapay zeka kütüphaneleri (NumPy, Pandas, OpenAI API) ile gerçek projeler geliştirin.",
                        Price = 399.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "047ca832-a2db-4477-bf14-c67a3180deb3-python-full.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-18),
                        Feature = new Feature { Duration = 42 },
                        CategoryId = categoryMap.GetValueOrDefault("Yazılım")
                    },
                    new Course
                    {
                        Name = "Modern React 19 & Next.js 15 ile Tam Kapsamlı Full-Stack Web Geliştirme",
                        Description = "Server Components, Server Actions, TypeScript, TailwindCSS, NextAuth ve PostgreSQL kullanarak endüstri standardında yüksek performanslı ve modern web uygulamaları inşa edin.",
                        Price = 449.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "cadcd1f8-cbb9-4f0a-ae06-477a0ea5ab75-fewfew.webp",
                        CreatedTime = DateTime.UtcNow.AddDays(-16),
                        Feature = new Feature { Duration = 48 },
                        CategoryId = categoryMap.GetValueOrDefault("Yazılım")
                    },
                    new Course
                    {
                        Name = "Docker, Kubernetes ve CI/CD ile DevOps Uzmanlığı",
                        Description = "Konteynerleştirme, Kubernetes cluster yönetimi, GitHub Actions ile CI/CD boru hatları, monitoring (Prometheus & Grafana) ve bulut dağıtım stratejilerini uygulamalı öğrenin.",
                        Price = 479.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "f87e0c63-d548-49e0-9076-7f2bfe201d48-kadirdev1.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-14),
                        Feature = new Feature { Duration = 36 },
                        CategoryId = categoryMap.GetValueOrDefault("Yazılım")
                    },

                    // İşletme (2 Kurs)
                    new Course
                    {
                        Name = "Stratejik Yönetim ve Girişimcilik: Sıfırdan Şirket Kurma Rehberi",
                        Description = "Fikirden ürüne, şirket kuruluşundan yatırım alma süreçlerine kadar bir girişimin tüm aşamalarını, iş modeli kanvası ve büyüme stratejileriyle öğrenin.",
                        Price = 349.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "217e40cc-1b13-406f-ac2d-4dba3948eca7-hocayilmaz.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-13),
                        Feature = new Feature { Duration = 24 },
                        CategoryId = categoryMap.GetValueOrDefault("İşletme")
                    },
                    new Course
                    {
                        Name = "Agile, Scrum ve Kanban ile Profesyonel Proje Yönetimi Masterclass",
                        Description = "Çevik proje yönetimi metodolojilerini gerçek vaka analizleriyle uygulayın. Jira, Sprint planlama, retrospektifler ve takım liderliği becerilerinizi geliştirin.",
                        Price = 299.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "4fb940ad-f04c-4551-b600-650d0bd54b36-hoca1ocfewjdsocfl.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-12),
                        Feature = new Feature { Duration = 20 },
                        CategoryId = categoryMap.GetValueOrDefault("İşletme")
                    },

                    // Finans ve Muhasebe (2 Kurs)
                    new Course
                    {
                        Name = "Temel ve Teknik Analiz ile Borsa & Yatırım Stratejileri",
                        Description = "Grafik okuma, indikatörler, formasyonlar, risk yönetimi, portföy çeşitlendirme ve temel bilanço analizi ile profesyonel yatırımcı bakış açısı kazanın.",
                        Price = 389.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "e31c2023-cf1e-435e-9fed-036dfb75e119-kadirfrewr.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-11),
                        Feature = new Feature { Duration = 28 },
                        CategoryId = categoryMap.GetValueOrDefault("Finans ve Muhasebe")
                    },
                    new Course
                    {
                        Name = "Uygulamalı Şirket Değerleme, Finansal Tablolar ve Bütçeleme",
                        Description = "Gelir tablosu, bilanço ve nakit akım tablosu analizi, DCF indirgenmiş nakit akımı modelleri ve şirket bütçeleme teknikleri ile kurumsal finans uzmanlığı edinin.",
                        Price = 329.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "images-1.webp",
                        CreatedTime = DateTime.UtcNow.AddDays(-10),
                        Feature = new Feature { Duration = 22 },
                        CategoryId = categoryMap.GetValueOrDefault("Finans ve Muhasebe")
                    },

                    // Ofiste Verimlilik (2 Kurs)
                    new Course
                    {
                        Name = "İleri Düzey Excel, Power BI ve Dashboard Raporlama",
                        Description = "Power Query, DAX fonksiyonları, dinamik pivot tablolar, makrolar ve interaktif Power BI dashboardları ile verilerinizi etkileyici raporlara dönüştürün.",
                        Price = 289.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "4fb96809-648d-4341-8a88-327652976626-deneme24.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-9),
                        Feature = new Feature { Duration = 30 },
                        CategoryId = categoryMap.GetValueOrDefault("Ofiste Verimlilik")
                    },
                    new Course
                    {
                        Name = "Notion, Obsidian ve Yapay Zeka ile Kişisel Bilgi ve Zaman Yönetimi",
                        Description = "İkinci Beyin (Second Brain) metodolojisi, Notion sistemleri, ChatGPT & Claude otomasyonları ile işlerinizi 10 kat hızlandırın ve odaklanmanızı artırın.",
                        Price = 229.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "a2858e01-20fa-48fd-90e6-8cec410f06ad-hoca1.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-8),
                        Feature = new Feature { Duration = 16 },
                        CategoryId = categoryMap.GetValueOrDefault("Ofiste Verimlilik")
                    },

                    // Kişisel Gelişim (2 Kurs)
                    new Course
                    {
                        Name = "Etkili İletişim, Beden Dili ve İkna Psikolojisi Eğitimi",
                        Description = "İş ve günlük hayatta sözlü/sözsüz iletişim incelikleri, mikro mimikler, retorik teknikleri ve ikna psikolojisi prensipleri ile etkinizi maksimize edin.",
                        Price = 259.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "e7c76a84-7da4-48da-b558-8a2991470588-hoca1fewf.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-7),
                        Feature = new Feature { Duration = 18 },
                        CategoryId = categoryMap.GetValueOrDefault("Kişisel Gelişim")
                    },
                    new Course
                    {
                        Name = "Liderlik Becerileri, Kriz Yönetimi ve Duygusal Zeka",
                        Description = "Takım motivasyonu, zor insanlarla iletişim, kriz anlarında soğukkanlı karar alma ve duygusal zekanızı geliştirerek ilham veren bir lider olun.",
                        Price = 279.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "3decb292-3de9-4934-94a8-0dfdb8e6b383-kadir-yilmaz-kurs432432.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-6),
                        Feature = new Feature { Duration = 21 },
                        CategoryId = categoryMap.GetValueOrDefault("Kişisel Gelişim")
                    },

                    // Tasarım (3 Kurs)
                    new Course
                    {
                        Name = "UI/UX Tasarım Masterclass: Figma ile Modern Web ve Mobil Arayüzler",
                        Description = "Kullanıcı deneyimi araştırması, tel kafes (wireframe), Figma auto-layout, komponent mimarisi, interaktif prototipleme ve tasarım sistemi oluşturma rehberi.",
                        Price = 419.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "f7375610-a3bd-4732-89da-d275b34d0b41-fsdfsd.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-5),
                        Feature = new Feature { Duration = 38 },
                        CategoryId = categoryMap.GetValueOrDefault("Tasarım")
                    },
                    new Course
                    {
                        Name = "Adobe Photoshop ve Illustrator ile Profesyonel Grafik Tasarım",
                        Description = "Sosyal medya tasarımları, kurumsal kimlik, logo oluşturma, afiş/broşür hazırlama ve illüstrasyon teknikleri ile sıfırdan tasarımcı olun.",
                        Price = 349.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "cadcd1f8-cbb9-4f0a-ae06-477a0ea5ab75-fewfew.webp",
                        CreatedTime = DateTime.UtcNow.AddDays(-4),
                        Feature = new Feature { Duration = 32 },
                        CategoryId = categoryMap.GetValueOrDefault("Tasarım")
                    },
                    new Course
                    {
                        Name = "Blender 3D Modelleme, Animasyon ve Gerçekçi Render Eğitimi",
                        Description = "Sıfırdan Blender arayüzü, 3D obje modelleme, UV mapping, materyal ve kaplama (texturing), ışıklandırma ve Cycles/Eevee render motorlarıyla harika görselleştirmeler.",
                        Price = 439.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "fe7aedeb-1f18-455b-907f-0595a8e1d10d-amd-ryzen-7-7800x3d431313.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-3),
                        Feature = new Feature { Duration = 44 },
                        CategoryId = categoryMap.GetValueOrDefault("Tasarım")
                    },

                    // Pazarlama (2 Kurs)
                    new Course
                    {
                        Name = "Kapsamlı Dijital Pazarlama: Google Ads, Meta Ads ve SEO Stratejileri",
                        Description = "Arama motoru optimizasyonu (SEO), Google Search & Display reklamları, Instagram/Facebook reklam hedeflemeleri ve dönüşüm oranı optimizasyonu (CRO).",
                        Price = 379.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "047ca832-a2db-4477-bf14-c67a3180deb3-python-full.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-3),
                        Feature = new Feature { Duration = 34 },
                        CategoryId = categoryMap.GetValueOrDefault("Pazarlama")
                    },
                    new Course
                    {
                        Name = "E-Ticaret ve Büyüme Hackleme (Growth Hacking) Uzmanlığı",
                        Description = "Shopify ve pazar yeri entegrasyonları, funnel kurma, e-posta pazarlaması, A/B testleri ve virallik döngüleri ile satışlarınızı katlayın.",
                        Price = 359.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "f87e0c63-d548-49e0-9076-7f2bfe201d48-kadirdev1.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-2),
                        Feature = new Feature { Duration = 26 },
                        CategoryId = categoryMap.GetValueOrDefault("Pazarlama")
                    },

                    // Sağlık ve Fitness (2 Kurs)
                    new Course
                    {
                        Name = "Bilimsel Temelli Fitness, Antrenman Programlama ve Beslenme",
                        Description = "Kas gelişimi (hipertrofi), yağ yakımı, makro besin planlaması, periodizasyon ve sakatlıklardan korunma teknikleri ile formda kalın.",
                        Price = 239.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "217e40cc-1b13-406f-ac2d-4dba3948eca7-hocayilmaz.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-2),
                        Feature = new Feature { Duration = 15 },
                        CategoryId = categoryMap.GetValueOrDefault("Sağlık ve Fitness")
                    },
                    new Course
                    {
                        Name = "Postür Düzeltme, Esneklik ve Masa Başı Çalışanlar İçin Egzersizler",
                        Description = "Boyun ve bel ağrılarını önleyen ergonomi rehberi, omurga sağlığı, günlük esneme rutinleri ve ev/ofis ortamında uygulanabilir hareketler.",
                        Price = 199.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "a2858e01-20fa-48fd-90e6-8cec410f06ad-hoca1.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-1),
                        Feature = new Feature { Duration = 12 },
                        CategoryId = categoryMap.GetValueOrDefault("Sağlık ve Fitness")
                    },

                    // Müzik (1 Kurs)
                    new Course
                    {
                        Name = "Sıfırdan Müzik Prodüksiyonu: FL Studio ve Ableton Live ile Beat Yapımı",
                        Description = "MIDI düzenleme, VST plugin kullanımı, beat yapımı, ses tasarımı (sound design), miksaj ve mastering temelleri ile kendi parçalarınızı üretin.",
                        Price = 389.99m,
                        UserId = KadirUserId,
                        UserName = KadirUserName,
                        Picture = "e31c2023-cf1e-435e-9fed-036dfb75e119-kadirfrewr.png",
                        CreatedTime = DateTime.UtcNow.AddDays(-1),
                        Feature = new Feature { Duration = 35 },
                        CategoryId = categoryMap.GetValueOrDefault("Müzik")
                    }
                };

                await courseCollection.InsertManyAsync(seedCourses);
                Console.WriteLine($"[DatabaseSeedHelper] ✅ Seeded {seedCourses.Count} new courses for Kadir Yılmaz across {categoryMap.Count} categories.");
            }
            else
            {
                Console.WriteLine($"[DatabaseSeedHelper] Database already contains {courseCount} courses. Skipping course seed.");
            }
        }

        private static async Task<Category> EnsureCategoryAsync(
            IMongoCollection<Category> collection,
            List<Category> existing,
            string name,
            string? parentId,
            bool showOnHome)
        {
            var found = existing.FirstOrDefault(c =>
                string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase) &&
                (c.ParentId ?? string.Empty) == (parentId ?? string.Empty));
            if (found != null)
                return found;

            var created = new Category
            {
                Name = name,
                ParentId = parentId,
                ShowOnHome = showOnHome
            };
            await collection.InsertOneAsync(created);
            existing.Add(created);
            return created;
        }
    }
}

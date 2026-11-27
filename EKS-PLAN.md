# Udemy Mikroservis Projesi — AWS EKS + Managed DB + Terraform Planı

Bu doküman, Udemy mikroservis projesini AWS EKS (stateless servisler) + AWS Managed Veri Katmanı (RDS, ElastiCache, Amazon MQ, S3) ve VPC/Security Group izolasyonu ile ayağa kaldırmak için canlı plan ve karar defteridir. Sohbet ettikçe alınan kararlar aşağıdaki tabloya işlenecektir.

---

## 1. Alınan Kararlar (Canlı Tablo)

| Konu | Karar | Durum |
|---|---|---|
| **Container Registry** | **GHCR (`ghcr.io`)** — Public veya `imagePullSecret` ile private | ✅ Kararlaştırıldı |
| **DB / Cache / Storage Mimarisi** | **Cluster içi DB yok.** Tüm stateful katman AWS Managed (+ MongoDB Atlas M0) | ✅ Kararlaştırıldı |
| **Ağ & Güvenlik** | **VPC + Security Group İzolasyonu** — RDS, ElastiCache ve Amazon MQ sadece EKS node SG'sinden erişilebilir (`publicly_accessible = false`) | ✅ Kararlaştırıldı |
| **EKS Kalıcılık (PVC)** | Gerekmiyor — EKS içinde sadece stateless .NET servisleri çalışacak | ✅ Kararlaştırıldı |
| **AWS Bölgesi (Region)** | `eu-north-1` (Stockholm — GameGaraj ile aynı; alternatif en yakın: `eu-central-1` Frankfurt) | ✅ Kararlaştırıldı |
| **Node Grubu (EKS Worker)** | EKS Managed Node Group (EC2): **`2 x c7i-flex.large`** (Free Tier uyumlu, 2 vCPU, 4 GB RAM/node — Control Plane AWS managed) | ✅ Kararlaştırıldı |
| **Dış Erişim & Domain** | **`ClusterIP` + Cloudflare Tunnel (`cloudflared`)** — `udemy.kadiryilmaz.online`, `udemygateway.kadiryilmaz.online` (AWS LB ücreti yok) | ✅ Kararlaştırıldı |
| **Secret Yönetimi** | **K8s `Secret`** (`terraform output` üzerinden script veya GitHub Secret sync ile; ESO/Secrets Manager yok) | ✅ Kararlaştırıldı |
| **K8s Deployment Yöntemi** | Saf K8s YAML (`infra/k8s`) vs Helm Chart (`infra/helm`) | ⏳ Sonra belirlenecek |

---

## 2. Veri ve Mesajlaşma Katmanı (EKS Dışı Managed Servisler)

[docker-compose.yml](file:///c:/Users/kadir/OneDrive/Desktop/Projeler/Udemy/docker-compose.yml) içindeki 7 altyapı servisinin AWS karşılıkları:

| # | Udemy Bileşeni | Servis / Teknoloji | Adet | Port | Not |
|---|---|---|---|---|---|
| 1 | **SQL Server** (`IdentityDb` + `OrderDb`) | **AWS RDS for SQL Server** (`sqlserver-ex`, `db.t3.micro`) | 1 | `1433` | Tek instance içinde 2 DB tutulur (Free Plan uyumlu) |
| 2 | **PostgreSQL** (`discountdb`) | **AWS RDS for PostgreSQL** (`db.t3.micro`) | 1 | `5432` | Free Tier uyumlu |
| 3 | **Redis** (`Basket.API`) | **AWS ElastiCache (Redis/Valkey)** | 1 | `6379` | Tek node (`cache.t3.micro`), Sentinel yok |
| 4 | **RabbitMQ** (`Catalog`, `Order`, `FakePayment`, `Invoice`) | **CloudAMQP (Little Lemur — $0)** | 1 | `5671` / `5672` | AWS Free Plan'da Amazon MQ RabbitMQ desteklenmediği için ücretsiz CloudAMQP |
| 5 | **MinIO** (`PhotoStock.API`) | **Amazon S3** | 1 bucket | HTTPS | `photos` bucket; MinIO yerine S3 kullanılır |
| 6 | **MongoDB** (`Catalog.API` — `CatalogDb`) | **MongoDB Atlas (M0 Free)** | 1 | `27017` | RDS'te MongoDB yok; Atlas AWS `eu-north-1` ücretsiz tier |

---

## 3. VPC & Security Group Mimarisi (Öğrenme Odağı)

* **VPC (`10.0.0.0/16`):**
  * **2 Public Subnet** (farklı AZ'lerde): EKS node'ları ve dışa açık LoadBalancer için *(NAT Gateway maliyeti olmadan internet çıkışı)*.
  * **2 Private (DB) Subnet** (farklı AZ'lerde): RDS, ElastiCache ve Amazon MQ için (`publicly_accessible = false`, dış dünyaya tamamen kapalı).
* **Security Group Zinciri:**
  * `sg-eks-nodes`: EKS worker node'larına atanır.
  * `sg-rds`: Sadece `sg-eks-nodes` kaynağından `1433` (SQL Server) ve `5432` (PostgreSQL) portlarına izin verir.
  * `sg-redis`: Sadece `sg-eks-nodes` kaynağından `6379` portuna izin verir.
  * `sg-mq`: Sadece `sg-eks-nodes` kaynağından `5671` (AMQPS) portuna izin verir.

---

## 4. Uygulama Servisleri (EKS İçi — 10 Stateless Servis)

[docker-compose.services.yml](file:///c:/Users/kadir/OneDrive/Desktop/Projeler/Udemy/docker-compose.services.yml) üzerinden EKS'e taşınacak servisler:

1. `udemy-identityserver` (`30001`)
2. `udemy-catalog-api` (`30011`)
3. `udemy-photostock-api` (`30012`)
4. `udemy-basket-api` (`30013`)
5. `udemy-discount-api` (`30014`)
6. `udemy-order-api` (`30015`)
7. `udemy-fakepayment-api` (`30016`)
8. `udemy-invoice-api` (`30017`)
9. `udemy-gateway` (`30000`)
10. `udemy-webui` (`30075`)

---

## 5. Uygulama Fazları

### Faz 1 — Terraform ile Ağ + Veri Katmanı + EKS (`infra/terraform-eks`)
- [ ] VPC, 2 Public Subnet, 2 Private DB Subnet, Internet Gateway, Route Tables
- [ ] Security Groups (`sg-eks-nodes`, `sg-rds`, `sg-redis`, `sg-mq`)
- [ ] EKS Cluster + Managed Node Group (`2 x t3.small` veya `t3.medium`)
- [ ] AWS RDS (SQL Server Express + PostgreSQL), ElastiCache (Redis), Amazon MQ (RabbitMQ), S3 Bucket
- [ ] `aws eks update-kubeconfig` ile lokal `kubectl` bağlantısı

### Faz 2 — MongoDB Atlas & GHCR Hazırlığı
- [ ] MongoDB Atlas M0 (`eu-north-1`) cluster oluşturulup connection string alınması
- [ ] 10 servisin `ghcr.io/<kullanici>/<servis>:<tag>` olarak build ve push edilmesi
- [ ] Private repo ise EKS namespace'inde `imagePullSecret` oluşturulması

### Faz 3 — Konfigürasyon & Kod Uyarlamaları
- [ ] Terraform output'larından gelen RDS / ElastiCache / Amazon MQ endpoint'lerinin K8s `Secret` ve `ConfigMap`'e aktarılması
- [ ] Amazon MQ için RabbitMQ bağlantısında TLS (`5671` / `UseSsl`) kontrolü
- [ ] `PhotoStock.API` için S3 endpoint / IAM veya Access Key ayarının yapılması

### Faz 4 — 10 Stateless Servisin EKS'e Deploy Edilmesi
- [ ] `udemy` namespace'i içinde 10 servisin deploy edilmesi
- [ ] `udemy-webui` dış erişim (`LoadBalancer` veya `port-forward`) ayarının yapılması

### Faz 5 — Doğrulama ve Temizlik
- [ ] Security Group izolasyonunun doğrulanması (RDS/Redis/MQ'nun dışarıdan kapalı, EKS'ten erişilebilir olması)
- [ ] WebUI üzerinden uçtan uca akış testi (Giriş → Katalog → Sepet → Sipariş)
- [ ] İş bitiminde önce K8s `LoadBalancer` servislerinin silinmesi, ardından `terraform destroy` ile tüm AWS kaynaklarının kapatılması

---

## 6. Maliyet, Süre & K3s vs EKS Notları
- **K3s vs EKS LoadBalancer & Domain Farkı:**
  - **K3s'te:** Dahili **ServiceLB (Klipper)** bileşeni sayesinde `type: LoadBalancer` dendiğinde ekstra bulut kaynağı açılmaz, trafik doğrudan mevcut node IP'sine yönlendirilir (ücretsizdir).
  - **EKS'te:** `type: LoadBalancer` dendiğinde AWS Cloud Controller otomatik olarak gerçek bir **AWS ELB/NLB** oluşturur (saatlik ek ücret yazar). Üstelik bu kaynak Terraform state'inde olmadığı için `kubectl delete svc` yapılmadan `terraform destroy` çalıştırılırsa VPC silinirken takılır.
  - **Domain (Cloudflare Tunnel):** EKS içinde de aynı `cloudflared` pod'unu çalıştırarak `udemy.kadiryilmaz.online` → `udemy-webui:30075` ve `udemygateway.kadiryilmaz.online` → `udemy-gateway:30000` yönlendirmesi yapabiliriz. Böylece ne AWS Load Balancer açmaya ne de inbound port açmaya gerek kalır. *(Not: AWS'nin kendi yöntemi istenseydi `ALB Ingress Controller + ACM SSL + Route 53` kullanılırdı.)*
- **Apply / Destroy Süresi:** RDS + ElastiCache + Amazon MQ nedeniyle `terraform apply` ve `destroy` ~25–30 dk sürer.
- **NAT Gateway:** Kullanılmayacak (EKS node'ları public subnet'te, DB'ler private subnet'te), böylece NAT Gateway saatlik ücreti yazmaz.
- **Temizlik Sırası:** İleride `LoadBalancer` açılırsa `terraform destroy` öncesi mutlaka `kubectl delete svc ...` ile silinmelidir.

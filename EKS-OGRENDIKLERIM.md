# AWS EKS, GitOps & Dağıtık Sistemler — Öğrenilenler ve Çözümler

Bu doküman, Udemy mikroservis projesini AWS EKS üzerine taşırken karşılaştığımız gerçek sorunları, kök nedenlerini ve nasıl çözdüğümüzü özetler.

---

## 1. EKS vs K3s Mimari Farkları

| Konu | K3s (Self-Managed) | AWS EKS (Managed) |
|---|---|---|
| **Control Plane (CP)** | `cp1/cp2` EC2 açıp `etcd`, API Server biz yönetiriz; node RAM'ini tüketir. | **AWS yönetir** (2+ API Server, 3 `etcd`, HA). EC2 listesinde görünmez, worker RAM'inden **0 MB** yer. |
| **Control Plane Logs: `off`** | — | Scheduler veya API Server kapalı demek değildir; sadece **CloudWatch'a log gönderiminin kapalı** olduğunu gösterir (ücret yazmaması için kapalı bırakılır). |
| **`kubectl` Erişimi** | Sunucuya SSH/Termius ile girip veya statik `kubeconfig` ile bağlanılır. | SSH gerekmez. `aws eks update-kubeconfig` ile lokal PC'den bağlanılır; her komutta `aws eks get-token` anlık IAM token üretir. |
| **`kubectl port-forward`** | — | Lokal PC ↔ AWS EKS API Server ↔ Pod arasında şifreli geçici tünel kurar (`localhost:8080` → `argocd:443`). |
| **`type: LoadBalancer`** | Dahili `ServiceLB (Klipper)` ücretsizdir, ekstra kaynak açmaz. | AWS otomatik ücretli **ELB/NLB** açar; `terraform destroy` öncesi `kubectl delete svc` ile silinmezse VPC silinirken takılır. |

---

## 2. AWS Free Plan Sınırları ve Maliyet Optimizasyonu

- **EC2 Worker Node:** `t3.medium` Free Plan'da engelliydi → **`c7i-flex.large`** (2 vCPU, 4 GB RAM, Free Tier uyumlu) seçildi (`2` adet).
- **NAT Gateway Yerine Public Subnet:** EKS node'ları Public Subnet'te, RDS/ElastiCache Private Subnet'te tutularak NAT Gateway saatlik ücreti sıfırlandı.
- **2 RDS Kotası:** AWS Free Plan aynı anda en fazla **2 RDS** izin veriyor. Tek **RDS SQL Server Express (`db.t3.micro`)** içinde hem `IdentityDb` hem `OrderDb` tutularak (sunucu ortak, DB'ler ayrı) 2. RDS hakkı **RDS PostgreSQL (`discountdb`)** için korundu.
- **Managed Alternatifler (`$0`):**
  - **MongoDB** (RDS'te yok, DocumentDB pahalı) → **MongoDB Atlas M0 ($0)**
  - **RabbitMQ** (`mq.t3.micro` Amazon MQ desteklemiyor) → **CloudAMQP Little Lemur ($0)**
  - **MinIO** → **Amazon S3** (`udemy-eks-photos-...`)

---

## 3. VPC & Security Group İzolasyonu

- RDS ve ElastiCache `publicly_accessible = false` olarak **Private Subnet**'lerde açıldı.
- `rds-sg` (`1433`, `5432`) ve `redis-sg` (`6379`) kurallarına sadece **EKS Cluster Security Group**'undan gelen trafiğe izin verildi; internetten doğrudan erişim tamamen kapatıldı.

---

## 4. Multi-Replica (`replicas: 2`) ile Ortaya Çıkan Kritik Sorunlar & Çözümler

### A) `401 Unauthorized` ve Tüm Kursların Kaybolması (`0 Kurs`)
- **Sorun:** `udemy-identityserver` `replicas: 2` yapılınca ana sayfada giriş yapmamışken bile `0 kurs` görünmeye başladı (`Catalog.API` ve `Basket.API` → `401 Unauthorized`).
- **Kök Neden:** WebUI ziyaretçi modunda bile `ClientCredentials` (M2M) token'ı alır. IdentityServer'daki `.AddDeveloperSigningCredential()` her pod'un yerel diskinde farklı bir `tempkey.jwk` üretti. Pod 1'in imzaladığı token'ı, API'ler Pod 2'den aldığı public key ile doğrulayamadı. *(GameGaraj'da Keycloak anahtarları ortak PostgreSQL'de tuttuğu için bu sorun olmuyordu; Duende'nin kendi `KeyManagement` özelliği ise ücretli lisansta.)*
- **Çözüm:** `SigningKeyHelper` ([SigningKeyHelper.cs](file:///c:/Users/kadir/OneDrive/Desktop/Projeler/Udemy/Udemy.NewIdentityServer/Services/SigningKeyHelper.cs)) yazarak ilk açılan pod'un `RSA.Create(2048)` anahtarını SQL Server `dbo.SigningKeys` tablosuna kaydetmesini, diğer pod'ların aynı anahtarı okumasını sağladık.

### B) "Beni Hatırla" Dememe Rağmen Sürekli Şifre Sorması
- **Sorun:** `udemy-webui` 2 replica'ya çıkınca her birkaç istekte bir oturum düşüyordu.
- **Kök Neden:** ASP.NET Core `DataProtection` cookie şifreleme anahtarlarını varsayılan olarak pod içinde tutar. Pod 1'in şifrelediği cookie'yi Pod 2 çözemez.
- **Çözüm:** `Microsoft.AspNetCore.DataProtection.StackExchangeRedis` ile anahtarları **ElastiCache Redis**'te ortaklaştırdık ([Program.cs](file:///c:/Users/kadir/OneDrive/Desktop/Projeler/Udemy/Udemy.WebUI/Program.cs)); ayrıca "Beni hatırla" kaldırılıp oturum sabit **7 gün** yapıldı.

### C) Pod Dağılımı, RollingUpdate ve Taint/Toleration
- **Eşit Dağılım:** Her servise `replicas: 2`, `topologySpreadConstraints` (`maxSkew: 1`) ve `podAntiAffinity` eklendi.
- **RollingUpdate Davranışı:** Güncelleme sırasında eski pod'lar kapanmadan yeni pod'lar açıldığı için tüm yeni pod'lar geçici olarak tek node'da toplanabilir; **Descheduler** CronJob'ı (`*/5 * * * *`) sonraki turda bunları yeniden dengeler.
- **Taint / Toleration (GameGaraj Dersi):** `aws-wk2` node'unda `gamegaraj=only:NoSchedule` taint'i olduğu için `cloudflared` pod'u oraya gidemiyordu. `toleration` eklenince çözüldü.

---

## 5. Cloudflare Tunnel & GitOps Akışı

- **Neden `http://` Service URL?** SSL/TLS sadece **Kullanıcı ↔ Cloudflare** arasındadır. Cloudflare'den tünel içindeki `cloudflared` pod'una trafik şifreli gelir; cluster içinde pod `http://+:30075` dinlediği için `http://udemy-webui.udemy.svc.cluster.local:30075` yazılır. *(ArgoCD gibi kendi self-signed HTTPS'i olan servislerde `https://...:443` + **No TLS Verify** açılır.)*
- **Secret Sync vs GitOps:** Secret'lar GitHub'daki `EKS_SECRETS_JSON` üzerinden `eks-secret-sync.yml` ile basılır; uygulamalar ise `helm/apps/root-apps.yaml` (ArgoCD App-of-Apps) ile GitHub'dan otomatik senkronlanır.

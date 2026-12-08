# CloudSpend – FinOps Unit-Economics Model

Scope: monthly cost of running CloudSpend for **10,000 monthly active users (MAU)**, and the cost per user.
Prices were taken from each provider's public pricing page on 5 Dec 2026 (sources at the end). Usage figures are our own assumptions and are listed so they can be challenged.

## 1. Current cost (course project)

All tiers run on free plans, so today's bill is **$0 / month**.

| Tier | Service | Plan today | Cost |
|---|---|---|---|
| 1 Edge / DNS | Cloudflare | Free | $0 |
| 2 Frontend | Cloudflare Pages | Free | $0 |
| 3 Backend | Render Web Service | Free | $0 |
| 4 Database | Neon PostgreSQL | Free | $0 |
| 5 Object storage | Supabase Storage | Free | $0 |
| Domain | `cloudspend.me` | First year via GitHub Student Developer Pack | $0 (year 1) |

The free plans are not enough for 10,000 users. The limits that break first are in section 4.

### Regions

| Tier | Region |
|---|---|
| Render web service (API) | Ohio (US East) |
| Neon PostgreSQL | AWS US East 2 (Ohio) |
| Supabase Storage | Oceania (Sydney), ap-southeast-2 |
| Cloudflare edge | Global (nearest data centre to each user) |

The API and the database run in the same region, so each query is a short hop inside one data centre area and no query crosses an ocean. Users far from Ohio pay the round-trip time only for API calls; static files come from the nearest Cloudflare data centre. Receipt files do not pass through the API: the browser uploads to and downloads from Supabase directly with pre-signed URLs, so the Sydney storage region affects only the user's own upload and download speed, not API latency or Render bandwidth.

## 2. Usage assumptions for 10,000 MAU

| Assumption | Value |
|---|---|
| Sessions per user per month | 4 |
| API requests per session | 25 |
| **API requests per month** | **1,000,000** (about 0.4 requests/second on average) |
| API response size (JSON) | about 2 KB, so about 2 GB/month outbound from Render |
| Sessions per month | 40,000 (10,000 MAU x 4) |
| CDN requests for static files | about 320,000 per month (8 files per session: HTML, CSS, JS, images), served by Cloudflare Pages |
| Requests through the Cloudflare proxy | about 1,320,000 per month (320,000 static + 1,000,000 API) |
| DNS queries | about 100,000 per month (2 to 3 authoritative lookups per session after resolver caching) |
| Render runtime | 730 hours per month (one always-on instance) |
| Users who upload receipts | 30% of MAU, 3 receipts each per month |
| **New receipts per month** | **9,000**, about 0.4 MB each = **3.6 GB/month** |
| Receipt storage after 12 months | about 43 GB |
| Receipt downloads (viewing) | about 2 views per receipt = about 7 GB/month egress |
| Expense rows | 50 per user per month, about 0.5 KB each = about 0.25 GB/month |
| Database size after 12 months | about 3 GB |
| Neon compute | 0.25 CU running all month (about 730 hours, since traffic keeps it awake) |

## 3. Monthly cost at 10,000 MAU

| Tier | Service and plan | How it is calculated | Month 1 | Month 12 |
|---|---|---|---|---|
| 1 Edge / DNS | Cloudflare Free | Proxy, DNS, TLS and WAF basics are included | $0.00 | $0.00 |
| 2 Frontend | Cloudflare Pages Free | 500 builds/month limit; we deploy far less often | $0.00 | $0.00 |
| 3 Backend | Render, 0.5 CPU / 512 MB instance | $7 flat; about 2 GB egress is inside the 5 GB included | $7.00 | $7.00 |
| 4 Database | Neon Launch | 0.25 CU x 730 h x $0.106 = $19.35, plus storage at $0.35/GB (0.25 GB, then 3 GB) | $19.43 | $20.40 |
| 5 Storage | Supabase Pro | $25 base; 100 GB storage and 250 GB egress are included, so 43 GB and 7 GB fit | $25.00 | $25.00 |
| Domain | `.me` renewal | Estimate about $20/year (check the Namecheap renewal price) | $1.67 | $1.67 |
| **Total** | | | **$53.10** | **$54.06** |

**Cost per user (cost per MAU)**
- Month 1: $53.10 / 10,000 = **$0.0053 per user per month**
- Month 12: $54.06 / 10,000 = **$0.0054 per user per month**
- Per year: about **$0.065 per user**

For comparison, a premium plan priced at $1/user/month would give a gross margin of about 99% on infrastructure alone. Even at $0.10/user/month the infrastructure costs about 5% of revenue.

## 4. What breaks on the free plans, and what it forces

| Limit (free plan) | Why 10,000 MAU exceeds it | Upgrade |
|---|---|---|
| Supabase Free: 1 GB file storage | 3.6 GB of new receipts in month 1 | Supabase Pro ($25) |
| Supabase Free: projects pause after 1 week of inactivity | A paused project means failed uploads | Supabase Pro |
| Neon Free: 100 CU-hours per project per month | 0.25 CU all month needs about 183 CU-hours | Neon Launch (pay as you go) |
| Render Free: 512 MB instance with usage limits and idle spin-down | First request after idle is slow; no guaranteed uptime | Render paid instance ($7) |

## 5. Cost drivers and how to reduce them

1. **Supabase Pro is 47% of the bill.** It is a flat fee, so cost per user falls as MAU grows. At the assumed upload rate the 100 GB included storage lasts about 27 months.
2. **Neon compute is 36%.** Keep the pool at 5 connections (already done) so the database can stay at 0.25 CU. Add an index on `(user, date)` before scaling.
3. **Receipts dominate storage.** Compress images in the browser before upload (for example, to 0.2 MB). That halves storage and egress.
4. **Direct uploads protect the backend.** Receipt bytes go from the browser to Supabase with pre-signed URLs, so Render bandwidth and CPU stay small. This is why one cheap instance can serve 10,000 users.
5. **Cloudflare caching.** Static files are served by Cloudflare Pages, not by Render, so frontend traffic costs nothing.

## 6. Risks to the estimate

- If users upload larger photos (2 MB instead of 0.4 MB), storage becomes about 18 GB/month and passes the 100 GB included in about 5.5 months. Overage is $0.0213 per extra GB, so it stays small.
- If the API needs more than one small instance, Render adds $7 per instance, or $25 for a 1 CPU instance.
- The Neon figure assumes the database never scales above 0.25 CU. Heavy reporting queries would raise it.
- Prices change; the next review is due before any launch.

## Sources

- Render pricing: https://render.com/pricing.md
- Neon pricing: https://neon.com/pricing
- Supabase pricing: https://supabase.com/pricing.md
- Cloudflare Pages limits: https://developers.cloudflare.com/pages/platform/limits
# Bicuist.com — download site + activation server

Hosts **bicuist.com** (free EXE download) and the **activation API** the desktop app uses when a user scans the QR code on their phone.

## Flow

```
PC: CleanupTool.exe (no licence for this PC)
  → QR / link: https://bicuist.com/activate/{sessionId}
Phone: opens activation page
  → "Redirecting to partner app page"
  → OGAds best verified offer for device/region (Play Store / App Store only)
  → if none: AdBlueMedia offer feed (app-install CPE/CPI only)
  → if none: grace activation (free unlock — only bot-speed bursts are blocked)
  → if partner offer: Play Store / App Store → postback → licence signed
  → if grace: licence signed immediately on phone
Desktop SSE → "confirmed"
```

## Quick start (local)

```powershell
cd web
copy .env.example .env
npm install
npm run generate-keys
# Paste LICENSE_PRIVATE_KEY_PEM into .env and set OGADS_API_KEY
npm run dev
```

Set desktop app for local testing:

```powershell
$env:BICUIST_Activation__ServerBase = "http://localhost:3000"
dotnet run --project src\CleanupTool.App\CleanupTool.App.csproj
```

## Production setup

### 1. Namecheap → Cloudflare

1. Add **bicuist.com** to [Cloudflare](https://cloudflare.com) (free plan).
2. Change nameservers at Namecheap to Cloudflare’s.
3. SSL/TLS mode: **Full** (or Flexible if your host has no HTTPS yet).

### 2. Deploy the Node server

Deploy this `web/` folder to **Railway**, **Render**, or a VPS:

- **Build:** `npm install`
- **Start:** `npm start`
- **Env vars:** copy from `.env.example`
- **Custom domain:** `bicuist.com` (and optionally `www` → redirect to apex)

Upload the published EXE:

```powershell
# From repo root after publish
copy release\CleanupTool.exe web\public\download\CleanupTool.exe
```

### 3. OGAds dashboard

1. **Offers API key:** [members.ogads.com/tools/offer-api](https://members.ogads.com/tools/offer-api) → set `OGADS_API_KEY`
2. **Postback URL** (Tools → Postback URL):

```
https://bicuist.com/api/ogads/postback?offer_id={offer_id}&aff_sub4={aff_sub4}&ip={session_ip}
```

`aff_sub4` is the activation session id — this ties the conversion back to the PC waiting on SSE.

### 4. OGAds offerwall fallback (optional)

When the Offers API has no verified single offer (common in some regions), enable OGAds’s hosted wall:

1. In Cloudflare for **bicuist.com**, add DNS: `offers` CNAME → `ogadswall.com`
2. OGAds dashboard → **Tools → Offerwall → Domains** → add `offers.bicuist.com`
3. Railway env: `OGADS_OFFERWALL_BASE_URL=https://offers.bicuist.com`

Postback stays the same (`/api/ogads/postback`); `aff_sub4` is the activation session id.

### 5. AdBlueMedia (second offer source)

When OGAds has no verified single offer, the server tries **AdBlueMedia’s offer feed** (same Play Store validation, survey junk filtered out).

1. Dashboard → **API Keys** → copy **User ID** and **Offers API Key**
2. Railway env:
   - `ADBLUEMEDIA_USER_ID=496680`
   - `ADBLUEMEDIA_OFFERS_API_KEY=<offers api key>`
3. **Postback URL** (dashboard → Postback URL):

```
https://bicuist.com/api/adbluemedia/postback?offer={offer_id}&payout_cents={payout_cents}&s1={s1}&status={status}&lead_id={lead_id}
```

`s1` is the activation session id (set automatically when the feed is fetched). Postbacks arrive from `52.52.73.138` (and optionally GCP ranges).

**Note:** AdBlueMedia inventory is geo-specific. Some regions (e.g. Morocco) may only get survey offers, which we reject — the chain then falls through to the OGAds offerwall if configured.

### 6. Desktop app public key

After `npm run generate-keys`, set on release builds:

```
BICUIST_ACTIVATION_PUBKEY=<publicKeyBase64 from script>
```

Never commit the private key.

## API (used by CleanupTool.exe)

| Method | Path | Purpose |
|--------|------|---------|
| POST | `/session/start` | `{ "pcId": "..." }` → `{ sessionId, activationUrl }` |
| GET | `/session/events?sessionId=` | SSE status stream |
| GET | `/activate/:sessionId` | Phone activation page |
| GET | `/api/ogads/postback` | OGAds conversion webhook |
| GET | `/api/adbluemedia/postback` | AdBlueMedia conversion webhook |

## DNS summary

| Record | Target |
|--------|--------|
| `@` A/CNAME | Your host (Railway/Render/VPS) |
| `www` CNAME | `@` or same host |

Do **not** CNAME the root to `ogadswall.com` unless you want OGAds’s generic offerwall instead of this custom activation flow.

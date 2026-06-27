/** OGAds postback source IPs (from OGAds reference integration). */
export const OGADS_POSTBACK_IPS = new Set([
  '50.18.215.132', '50.18.215.133', '50.18.215.134', '50.18.215.135',
  '107.21.28.235', '107.21.36.214', '107.23.2.46', '107.23.2.50',
  '54.64.15.176', '54.64.21.195',
  '54.94.179.76', '54.207.34.180', '54.207.36.218',
  '54.246.166.8', '54.246.166.9', '54.246.166.12', '54.246.166.17',
  '209.170.120.242', '209.170.120.243', '209.170.120.244'
]);

const STORE_URL = /play\.google\.com\/store\/apps|apps\.apple\.com\/app|itunes\.apple\.com\/app|market\.android\.com\/details/i;
const APK_URL = /\.apk(\?|$|\/)/i;
const APK_CONTENT = /application\/vnd\.android\.package-archive/i;
/** Known sideload / fake-app hosts seen in OGAds CPI chains (not Play Store). */
const SIDeload_HOST =
  /porvt\.top|kingqf\.com|mion\.top|apkpure|apkmirror|uptodown|apk\.|\/tgx[\W_]|tgx_\d/i;

/**
 * Block survey / lead-gen walls and fake messenger APK campaigns.
 * Real Play Store app installs must prove a store URL in the redirect chain.
 */
const BLOCKED_LEADGEN =
  /lead gen|survey|email submit|pin submit|sms submit|vpn|casino|betting|\.apk|download apk|direct download|multi geo.*incent|score to|tap to claim|click to claim|claim your bonus|claim your reward|unlock special offers|swipe|telegram\s*x|whatsapp|whats\s*app|plus\s*messenger|gb\s*whatsapp|fm\s*whatsapp|yo\s*whatsapp/i;

function isMobileUserAgent(userAgent) {
  return /android|iphone|ipad|ipod|mobile/i.test(userAgent || '');
}

function detectPlatform(userAgent) {
  if (/android/i.test(userAgent)) return 'android';
  if (/iphone|ipad|ipod/i.test(userAgent)) return 'ios';
  return 'unknown';
}

export function clientIp(req) {
  const cf = req.headers['cf-connecting-ip'];
  if (typeof cf === 'string' && cf.length > 0) return cf.trim();

  const realIp = req.headers['x-real-ip'];
  if (typeof realIp === 'string' && realIp.length > 0) return realIp.trim();

  const forwarded = req.headers['x-forwarded-for'];
  if (typeof forwarded === 'string' && forwarded.length > 0) {
    return forwarded.split(',')[0].trim();
  }

  return req.socket.remoteAddress?.replace(/^::ffff:/, '') || '127.0.0.1';
}

function normalizeOffers(body) {
  if (Array.isArray(body?.offers)) return body.offers;
  if (Array.isArray(body?.data)) return body.data;
  return [];
}

function pickOfferLink(offer) {
  return offer.link || offer.url || offer.click_url || offer.offer_url || null;
}

function pickOfferId(offer) {
  return offer.offerid ?? offer.offer_id ?? offer.id ?? '';
}

function pickOfferName(offer) {
  return offer.name_short || offer.name || offer.title || offer.offer_name || 'Partner app';
}

function offerDeviceMatches(offer, platform) {
  const device = String(offer.device ?? offer.devices ?? '').toLowerCase();
  if (!device || device === 'all' || device.includes('both')) return true;
  if (platform === 'android') return device.includes('android');
  if (platform === 'ios') return device.includes('iphone') || device.includes('ipad') || device.includes('ios');
  return true;
}

/** Survey walls list Desktop; real App Installs are mobile-only. */
function isMobileOnlyOffer(offer) {
  const device = String(offer.device ?? offer.devices ?? '').toLowerCase();
  if (!device) return true;
  return !device.includes('desktop') && !device.includes('windows') && !device.includes('mac os');
}

function urlsToInspect(url) {
  const out = [url];
  try {
    const parsed = new URL(url);
    for (const key of ['redirect', 'url', 'destination', 'target', 'deep_link', 'link']) {
      const value = parsed.searchParams.get(key);
      if (!value) continue;
      try {
        out.push(decodeURIComponent(value));
      } catch {
        out.push(value);
      }
    }
  } catch {
    /* ignore malformed URLs */
  }
  return out;
}

function isUnsafeRedirectUrl(url) {
  if (typeof url !== 'string' || url.length === 0) return false;
  const lower = url.toLowerCase();
  return APK_URL.test(url) || SIDeload_HOST.test(lower);
}

/**
 * Follow the affiliate redirect chain and only allow offers that reach an official app store.
 * Rejects APK sideloads (e.g. fake "Telegram X" → tgx_12.6.4.apk).
 */
export async function validateOfferRedirect(affiliateUrl, userAgent) {
  if (typeof affiliateUrl !== 'string' || affiliateUrl.length === 0) {
    return { ok: false, reason: 'missing-link' };
  }

  if (isOfficialStoreUrl(affiliateUrl)) {
    return { ok: true, storeUrl: affiliateUrl, trackingUrl: affiliateUrl };
  }

  let current = affiliateUrl;
  const ua = userAgent || 'Mozilla/5.0 (Linux; Android 14) Mobile Safari/537.36';

  for (let hop = 0; hop < 14; hop++) {
    for (const candidate of urlsToInspect(current)) {
      if (isUnsafeRedirectUrl(candidate)) {
        return { ok: false, reason: 'apk-sideload', url: candidate };
      }
      if (isOfficialStoreUrl(candidate)) {
        return { ok: true, storeUrl: candidate, trackingUrl: affiliateUrl };
      }
    }

    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 5000);
    let resp;
    try {
      resp = await fetch(current, {
        method: 'GET',
        redirect: 'manual',
        signal: controller.signal,
        headers: {
          'User-Agent': ua,
          Accept: 'text/html,application/xhtml+xml,*/*'
        }
      });
    } catch (err) {
      clearTimeout(timer);
      return { ok: false, reason: 'network', detail: err instanceof Error ? err.message : String(err) };
    }
    clearTimeout(timer);

    const contentType = resp.headers.get('content-type') ?? '';
    if (APK_CONTENT.test(contentType) || isUnsafeRedirectUrl(resp.url || current)) {
      return { ok: false, reason: 'apk-sideload', url: resp.url || current };
    }

    if (isOfficialStoreUrl(resp.url || '')) {
      return { ok: true, storeUrl: resp.url, trackingUrl: affiliateUrl };
    }

    const location = resp.headers.get('location');
    if (location && resp.status >= 300 && resp.status < 400) {
      current = location.startsWith('http') ? location : new URL(location, current).href;
      continue;
    }

    if (resp.status === 200 && contentType.includes('text/html')) {
      const html = await resp.text();
      if (/\.apk|tgx_|package-archive|porvt\.top|kingqf\.com|mion\.top/i.test(html)) {
        return { ok: false, reason: 'apk-sideload', url: current };
      }
      const storeMatch = html.match(/https:\/\/play\.google\.com\/store\/apps\/details\?[^"'\\s]+/i)
        || html.match(/https:\/\/apps\.apple\.com\/app\/[^"'\\s]+/i);
      if (storeMatch && isOfficialStoreUrl(storeMatch[0])) {
        return { ok: true, storeUrl: storeMatch[0], trackingUrl: affiliateUrl };
      }
    }

    return { ok: false, reason: 'no-official-store', url: resp.url || current };
  }

  return { ok: false, reason: 'too-many-redirects' };
}

/** Keep mobile app-install offers. Drop survey walls + obvious sideload signals. */
export function filterAppStoreCandidates(offers, userAgent) {
  const platform = detectPlatform(userAgent);

  return offers.filter((offer) => {
    const text = `${offer.name ?? ''} ${offer.description ?? ''} ${offer.adcopy ?? ''} ${offer.name_short ?? ''}`;
    if (BLOCKED_LEADGEN.test(text)) return false;

    const link = pickOfferLink(offer) ?? '';
    if (APK_URL.test(link) || isUnsafeRedirectUrl(link)) return false;
    if (!offerDeviceMatches(offer, platform)) return false;
    if (!isMobileOnlyOffer(offer)) return false;

    return true;
  });
}

export function isOfficialStoreUrl(url) {
  return typeof url === 'string' && STORE_URL.test(url) && !APK_URL.test(url);
}

export async function resolveToStoreUrl(affiliateUrl, userAgent) {
  const result = await validateOfferRedirect(affiliateUrl, userAgent);
  return result.ok ? result.storeUrl : null;
}

async function requestOffers(apiKey, endpoint, params) {
  const url = `${endpoint.replace(/\/$/, '')}?${params.toString()}`;
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 8000);
  const resp = await fetch(url, {
    headers: { Authorization: `Bearer ${apiKey}` },
    signal: controller.signal
  });
  clearTimeout(timer);

  if (!resp.ok) {
    throw new Error(`OGAds API HTTP ${resp.status}`);
  }

  const body = await resp.json();
  if (!body.success) {
    throw new Error(body.error || 'OGAds API returned success=false');
  }

  return normalizeOffers(body);
}

export async function fetchBestOffer(opts) {
  const { apiKey, endpoint, ip, userAgent, affSub4, limit } = opts;

  if (!apiKey) {
    throw new Error('OGADS_API_KEY is not configured on the server');
  }

  if (!isMobileUserAgent(userAgent)) {
    throw new Error('Open this link on your phone to continue activation.');
  }

  const ctypeAttempts = ['1'];
  let lastError = 'No partner app offers for your region';

  for (const ctypeValue of ctypeAttempts) {
    const params = new URLSearchParams({
      ip,
      user_agent: userAgent,
      aff_sub4: affSub4,
      limit: limit || '25'
    });
    if (ctypeValue) params.set('ctype', ctypeValue);

    try {
      const raw = await requestOffers(apiKey, endpoint, params);
      const candidates = filterAppStoreCandidates(raw, userAgent);

      if (candidates.length === 0) {
        lastError = `No offers after filter (raw=${raw.length}, ctype=${ctypeValue || 'none'})`;
        continue;
      }

      const sorted = [...candidates].sort((a, b) => {
        const pa = Number(a.payout ?? a.epc ?? 0);
        const pb = Number(b.payout ?? b.epc ?? 0);
        return pb - pa;
      });

      for (const offer of sorted.slice(0, 12)) {
        const affiliateLink = pickOfferLink(offer);
        if (!affiliateLink) continue;

        const validation = await validateOfferRedirect(affiliateLink, userAgent);
        if (!validation.ok || !validation.storeUrl || !isOfficialStoreUrl(validation.storeUrl)) {
          console.log(
            `[ogads] skip unsafe offer: ${pickOfferName(offer)} (${validation.reason || 'no-play-store-url'}${validation.url ? ` → ${validation.url.slice(0, 80)}` : ''})`
          );
          continue;
        }

        console.log(
          `[ogads] verified store ip=${ip} ctype=${ctypeValue || 'none'} → ${pickOfferName(offer)} → ${validation.storeUrl.slice(0, 80)}`
        );
        return {
          offerId: String(pickOfferId(offer)),
          partnerAppName: String(pickOfferName(offer)),
          redirectUrl: validation.storeUrl
        };
      }

      lastError = `Offers found but none verified for Google Play / App Store (ctype=${ctypeValue || 'none'})`;
    } catch (err) {
      lastError = err instanceof Error ? err.message : String(err);
    }
  }

  console.warn(`[ogads] ${lastError}`);
  throw new Error(
    'No verified Google Play or App Store partner app is available right now. Please try again in a few minutes.'
  );
}

export function isOgadsOfferwallConfigured() {
  return Boolean(process.env.OGADS_OFFERWALL_BASE_URL?.trim());
}

/** Hosted OGAds offerwall (Tools → Offerwall in dashboard). aff_sub4 = activation session id. */
export function buildOgadsOfferwallUrl(sessionId) {
  const raw = process.env.OGADS_OFFERWALL_BASE_URL?.trim();
  if (!raw || !sessionId) return null;

  const url = new URL(raw.startsWith('http') ? raw : `https://${raw}`);
  url.searchParams.set('aff_sub4', sessionId);
  return url.toString();
}

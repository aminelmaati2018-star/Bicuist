import { validateOfferRedirect } from './ogads.js';

/** AdBlueMedia postback source (private server; they also use GCP ranges). */
export const ADBLUEMEDIA_POSTBACK_IPS = new Set(['52.52.73.138']);

const DEFAULT_FEED_URL =
  'https://de6jvomfbm0af.cloudfront.net/public/offers/feed.php';

/** Survey / pin-submit junk common in AdBlueMedia geo feeds. */
const BLOCKED_ADBLUE =
  /survey|aviator|spin the slot|score a goal|match predictor|mobile number|verify the pin|coin rewards|clickbox|gemez|tap to claim|claim your (bonus|reward)|unlock special|complete the survey|enter your mobile|pin submit|casino|betting|vpn/i;

/** Require real app-install style conversions (CPE/CPI). */
const APP_INSTALL_SIGNAL = /install|play \d|free trial|download the app|new users only|collect \d/i;

function isMobileUserAgent(userAgent) {
  return /android|iphone|ipad|ipod|mobile/i.test(userAgent || '');
}

function pickOfferName(offer) {
  return offer.name || offer.anchor || 'Partner app';
}

function filterAdBlueCandidates(offers) {
  return offers.filter((offer) => {
    const text = `${offer.name ?? ''} ${offer.anchor ?? ''} ${offer.conversion ?? ''}`;
    if (BLOCKED_ADBLUE.test(text)) return false;
    if (!APP_INSTALL_SIGNAL.test(text)) return false;
    return typeof offer.url === 'string' && offer.url.length > 0;
  });
}

export function isAdBlueMediaConfigured() {
  return Boolean(
    process.env.ADBLUEMEDIA_USER_ID?.trim() &&
      process.env.ADBLUEMEDIA_OFFERS_API_KEY?.trim()
  );
}

async function requestFeed(userId, apiKey, feedUrl, ip, userAgent, sessionId) {
  const url = new URL(feedUrl || DEFAULT_FEED_URL);
  url.searchParams.set('user_id', userId);
  url.searchParams.set('api_key', apiKey);
  url.searchParams.set('ip', ip);
  url.searchParams.set('user_agent', userAgent);
  url.searchParams.set('s1', sessionId);
  url.searchParams.set('s2', '');

  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 8000);
  const resp = await fetch(url.toString(), { signal: controller.signal });
  clearTimeout(timer);

  if (!resp.ok) {
    throw new Error(`AdBlueMedia feed HTTP ${resp.status}`);
  }

  const body = await resp.json();
  if (!Array.isArray(body)) {
    throw new Error('AdBlueMedia feed returned non-array JSON');
  }

  return body;
}

/**
 * Fetch the best verified app-install offer from AdBlueMedia's offer feed.
 * s1 on the click URL and postback is the activation session id.
 */
export async function fetchBestOffer(opts) {
  const userId = process.env.ADBLUEMEDIA_USER_ID?.trim() || '';
  const apiKey = process.env.ADBLUEMEDIA_OFFERS_API_KEY?.trim() || '';
  const feedUrl = process.env.ADBLUEMEDIA_FEED_URL?.trim() || DEFAULT_FEED_URL;
  const { ip, userAgent, sessionId } = opts;

  if (!userId || !apiKey) {
    throw new Error('AdBlueMedia is not configured on the server');
  }

  if (!sessionId) {
    throw new Error('sessionId is required for AdBlueMedia tracking');
  }

  if (!isMobileUserAgent(userAgent)) {
    throw new Error('Open this link on your phone to continue activation.');
  }

  const raw = await requestFeed(userId, apiKey, feedUrl, ip, userAgent, sessionId);
  const candidates = filterAdBlueCandidates(raw);

  if (candidates.length === 0) {
    console.warn(`[adbluemedia] No app-install offers after filter (raw=${raw.length}) ip=${ip}`);
    throw new Error('No verified app-install offers from AdBlueMedia for your region');
  }

  const sorted = [...candidates].sort((a, b) => {
    const pa = Number(a.payout ?? a.user_payout ?? a.epc ?? 0);
    const pb = Number(b.payout ?? b.user_payout ?? b.epc ?? 0);
    return pb - pa;
  });

  for (const offer of sorted.slice(0, 10)) {
    const affiliateLink = offer.url;
    const validation = await validateOfferRedirect(affiliateLink, userAgent);
    if (!validation.ok || !validation.storeUrl) {
      console.log(
        `[adbluemedia] skip unsafe offer: ${pickOfferName(offer)} (${validation.reason || 'no-play-store-url'}${validation.url ? ` → ${validation.url.slice(0, 80)}` : ''})`
      );
      continue;
    }

    console.log(
      `[adbluemedia] verified store ip=${ip} → ${pickOfferName(offer)} → ${validation.storeUrl.slice(0, 80)}`
    );
    return {
      offerId: String(offer.id ?? ''),
      partnerAppName: String(pickOfferName(offer)),
      redirectUrl: validation.storeUrl
    };
  }

  throw new Error(
    'AdBlueMedia offers found but none verified for Google Play / App Store'
  );
}

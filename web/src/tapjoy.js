import crypto from 'node:crypto';

/** Tapjoy reward callback source IPs (Unity Grow docs, May 2024). */
export const TAPJOY_POSTBACK_IPS = new Set([
  '18.215.207.89',
  '18.235.142.165',
  '23.20.255.113',
  '23.23.134.165',
  '3.210.188.32',
  '3.215.42.140',
  '3.217.209.177',
  '3.218.95.35',
  '3.219.236.53',
  '3.231.137.161'
]);

export function isTapjoyConfigured() {
  return Boolean(process.env.TAPJOY_SDK_KEY?.trim());
}

/** Deep link to the Tapjoy Web Offerwall for a phone activation session. */
export function buildTapjoyOfferwallUrl(sessionId) {
  const sdkKey = process.env.TAPJOY_SDK_KEY?.trim();
  if (!sdkKey || !sessionId) return null;

  const placement = process.env.TAPJOY_PLACEMENT?.trim() || '#WebOfferwall';
  const userId = encodeURIComponent(sessionId);
  const params = new URLSearchParams({
    cp: sessionId,
    event_name: placement
  });

  return `https://rewards.unity.com/owp/web/link/${sdkKey}/u/${userId}?${params.toString()}`;
}

export function buildTapjoyEmbedConfig(sessionId) {
  const sdkKey = process.env.TAPJOY_SDK_KEY?.trim();
  if (!sdkKey || !sessionId) return null;

  return {
    sdkKey,
    publisherUserId: sessionId,
    eventName: process.env.TAPJOY_PLACEMENT?.trim() || '#WebOfferwall',
    cp: sessionId
  };
}

function md5(value) {
  return crypto.createHash('md5').update(value, 'utf8').digest('hex');
}

/** Verify legacy GET callback: MD5("#{id}:#{snuid}:#{currency}:#{secret_key}") when secret is set. */
export function verifyTapjoyGetCallback(query, secretKey) {
  const snuid = String(query.snuid ?? '');
  const currency = String(query.currency ?? '');
  const id = String(query.id ?? '');
  const verifier = String(query.verifier ?? '');

  if (!snuid) {
    return { ok: false, reason: 'missing-snuid' };
  }

  const rewardId = id || `get-${snuid}-${currency}-${String(query.mac_address ?? 'na')}`;

  if (secretKey) {
    if (!id || !verifier) {
      return { ok: false, reason: 'missing-verifier' };
    }
    const expected = md5(`${id}:${snuid}:${currency}:${secretKey}`);
    if (verifier.toLowerCase() !== expected.toLowerCase()) {
      return { ok: false, reason: 'bad-verifier' };
    }
  }

  return { ok: true, sessionId: snuid, rewardId, partnerAppName: null };
}

/** Verify improved POST callback: HMAC-SHA256(body, secret). */
export function verifyTapjoyPostCallback(rawBody, signatureHeader, secretKey) {
  if (!signatureHeader || !secretKey) {
    return { ok: false, reason: 'missing-signature' };
  }

  const expected = crypto.createHmac('sha256', secretKey).update(rawBody, 'utf8').digest('hex');
  const provided = String(signatureHeader).trim().toLowerCase();
  if (provided !== expected.toLowerCase()) {
    return { ok: false, reason: 'bad-signature' };
  }

  let body;
  try {
    body = JSON.parse(rawBody);
  } catch {
    return { ok: false, reason: 'invalid-json' };
  }

  const sessionId = String(body.cp || body.user?.id || '');
  const rewardId = String(body.id || body.currency?.id || '');
  const partnerAppName =
    body.offer?.advertiser_app_name || body.offer?.name || 'Partner app';

  if (!sessionId || !rewardId) {
    return { ok: false, reason: 'missing-session' };
  }

  return { ok: true, sessionId, rewardId, partnerAppName };
}

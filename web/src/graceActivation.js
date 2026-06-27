const MS_MINUTE = 60 * 1000;

/** Shown on phone + desktop when no partner offer passed our rules. */
export const GRACE_ACTIVATION_MESSAGE =
  'No verified partner app is available for your region. Bicuist is unlocked on this PC for free.';

/** @type {Map<string, number[]>} timestamps of recent events per IP */
const sessionStartTimes = new Map();
const graceTimes = new Map();

function envInt(name, fallback) {
  const v = Number(process.env[name]);
  return Number.isFinite(v) && v > 0 ? Math.floor(v) : fallback;
}

function pruneRecent(list, windowMs, now) {
  const cutoff = now - windowMs;
  while (list.length > 0 && list[0] < cutoff) list.shift();
}

/**
 * Block only obvious automated bursts — not normal users on shared IPs.
 * @returns {boolean} true if allowed
 */
function allowBurst(map, ip, maxInWindow, windowMs) {
  const now = Date.now();
  let list = map.get(ip);
  if (!list) {
    list = [];
    map.set(ip, list);
  }
  pruneRecent(list, windowMs, now);
  if (list.length >= maxInWindow) return false;
  list.push(now);
  return true;
}

export function isGraceActivationEnabled() {
  return process.env.GRACE_ACTIVATION_ENABLED !== 'false';
}

function isMobileUserAgent(userAgent) {
  return /android|iphone|ipad|ipod|mobile/i.test(userAgent || '');
}

/** Desktop app hashes machine identity to 16 lowercase hex chars. */
function isValidPcId(pcId) {
  return typeof pcId === 'string' && /^[a-f0-9]{16}$/.test(pcId);
}

/** Reject only bot-speed session spam from one IP (default: 40/minute). */
export function allowSessionStart(ip) {
  const max = envInt('GRACE_BURST_SESSION_START_PER_MIN', 40);
  return allowBurst(sessionStartTimes, ip, max, MS_MINUTE);
}

/**
 * Free activation when no partner offer passes our rules.
 * Legit users are never capped by daily totals or low per-IP quotas.
 *
 * @returns {{ ok: true } | { ok: false, code: string, message: string }}
 */
export function tryGraceActivation({ pcId, ip, userAgent, session }) {
  if (!isGraceActivationEnabled()) {
    return {
      ok: false,
      code: 'disabled',
      message: 'Partner app installs are not available in your region yet.'
    };
  }

  if (!isMobileUserAgent(userAgent)) {
    return {
      ok: false,
      code: 'mobile_required',
      message: 'Open this link on your phone to continue activation.'
    };
  }

  if (!isValidPcId(pcId)) {
    return { ok: false, code: 'invalid_pc', message: 'Invalid activation session.' };
  }

  if (session?.graceUsed) {
    return {
      ok: false,
      code: 'session_used',
      message: 'This activation link was already used.'
    };
  }

  const maxBurst = envInt('GRACE_BURST_PER_MIN', 25);
  if (!allowBurst(graceTimes, ip, maxBurst, MS_MINUTE)) {
    console.warn(`[grace] burst limit ip=${ip}`);
    return {
      ok: false,
      code: 'burst',
      message: 'Too many requests at once. Wait a minute and try again.'
    };
  }

  if (session) session.graceUsed = true;
  return { ok: true };
}

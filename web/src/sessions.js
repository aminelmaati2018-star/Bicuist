import crypto from 'node:crypto';

/** @typedef {{ pcId: string, status: string, partnerAppName?: string, offerId?: string, offerSource?: string, createdAt: number, confirmedAt?: number, licenseToken?: string, signature?: string, activatedAt?: string, tapjoyRewardIds?: Set<string> }} Session */

/** @type {Map<string, Session>} */
const sessions = new Map();

/** @type {Map<string, Set<import('http').ServerResponse>>} */
const sseListeners = new Map();

const SESSION_TTL_MS = 30 * 60 * 1000;

export function createSession(pcId) {
  purgeExpired();
  const sessionId = crypto.randomBytes(16).toString('hex');
  sessions.set(sessionId, {
    pcId: String(pcId || '').trim().toLowerCase(),
    status: 'pending',
    createdAt: Date.now()
  });
  return sessionId;
}

export function getSession(sessionId) {
  purgeExpired();
  return sessions.get(sessionId) ?? null;
}

export function updateSession(sessionId, patch) {
  const session = getSession(sessionId);
  if (!session) return null;
  Object.assign(session, patch);
  sessions.set(sessionId, session);
  return session;
}

export function addSseListener(sessionId, res) {
  if (!sseListeners.has(sessionId)) sseListeners.set(sessionId, new Set());
  sseListeners.get(sessionId).add(res);
}

export function removeSseListener(sessionId, res) {
  sseListeners.get(sessionId)?.delete(res);
}

/**
 * @param {string} sessionId
 * @param {Record<string, unknown>} payload
 */
export function pushSessionEvent(sessionId, payload) {
  const data = JSON.stringify(payload);
  const line = `data: ${data}\n\n`;
  for (const res of sseListeners.get(sessionId) ?? []) {
    try {
      res.write(line);
    } catch {
      /* client gone */
    }
  }
}

/**
 * @param {string} sessionId
 * @param {string} status
 * @param {Record<string, unknown>} [extra]
 */
export function setSessionStatus(sessionId, status, extra = {}) {
  const session = updateSession(sessionId, { status, ...extra });
  if (!session) return null;
  pushSessionEvent(sessionId, { status, ...extra });
  return session;
}

/** @returns {boolean} true if this reward id is new for the session */
export function claimTapjoyReward(sessionId, rewardId) {
  const session = getSession(sessionId);
  if (!session || !rewardId) return false;
  if (!session.tapjoyRewardIds) session.tapjoyRewardIds = new Set();
  if (session.tapjoyRewardIds.has(rewardId)) return false;
  session.tapjoyRewardIds.add(rewardId);
  return true;
}

function purgeExpired() {
  const now = Date.now();
  for (const [id, session] of sessions) {
    if (now - session.createdAt > SESSION_TTL_MS) {
      sessions.delete(id);
      sseListeners.delete(id);
    }
  }
}

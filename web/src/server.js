import 'dotenv/config';
import express from 'express';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  createSession,
  getSession,
  addSseListener,
  removeSseListener,
  pushSessionEvent,
  setSessionStatus,
  claimTapjoyReward
} from './sessions.js';
import { signLicense } from './license.js';
import { clientIp, OGADS_POSTBACK_IPS } from './ogads.js';
import { ADBLUEMEDIA_POSTBACK_IPS } from './adbluemedia.js';
import { fetchPartnerOffer } from './partnerOffers.js';
import { allowSessionStart, tryGraceActivation, GRACE_ACTIVATION_MESSAGE } from './graceActivation.js';
import { buildSessionEvent } from './sessionEvents.js';
import {
  TAPJOY_POSTBACK_IPS,
  verifyTapjoyGetCallback,
  verifyTapjoyPostCallback
} from './tapjoy.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const publicDir = path.join(__dirname, '..', 'public');
const exeDownloadPath = path.join(publicDir, 'download', 'CleanupTool.exe');
const payloadZipPath = path.join(publicDir, 'download', 'payload.zip');
const payloadVersionPath = path.join(publicDir, 'download', 'payload.version');

function sendExeDownload(_req, res) {
  if (!fs.existsSync(exeDownloadPath)) {
    res.setHeader('Cache-Control', 'no-store');
    return res.status(503).type('text/plain').send(
      'CleanupTool.exe is being updated. Please try again in a few minutes.');
  }
  res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate');
  res.setHeader('Content-Type', 'application/octet-stream');
  res.setHeader('Content-Disposition', 'attachment; filename="CleanupTool.exe"');
  return res.sendFile(exeDownloadPath);
}

function sendPayloadZip(_req, res) {
  if (!fs.existsSync(payloadZipPath)) {
    return res.status(503).type('text/plain').send('Payload not ready yet.');
  }
  res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate');
  res.setHeader('Content-Type', 'application/zip');
  res.setHeader('Content-Disposition', 'attachment; filename="payload.zip"');
  return res.sendFile(payloadZipPath);
}

function sendPayloadVersion(_req, res) {
  if (!fs.existsSync(payloadVersionPath)) {
    return res.status(503).type('text/plain').send('');
  }
  res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate');
  res.setHeader('Content-Type', 'text/plain; charset=utf-8');
  return res.sendFile(payloadVersionPath);
}

const app = express();
app.set('trust proxy', true);

function handleTapjoyPostPostback(req, res) {
  const skipIpCheck = process.env.TAPJOY_SKIP_POSTBACK_IP_CHECK === 'true';
  const ip = clientIp(req);

  if (!skipIpCheck && !TAPJOY_POSTBACK_IPS.has(ip)) {
    return res.status(403).json({ success: false, error: 'Unauthorized postback source' });
  }

  const secretKey = process.env.TAPJOY_SECRET_KEY?.trim() || '';
  if (!secretKey) {
    return res.status(503).json({ success: false, error: 'TAPJOY_SECRET_KEY is required for POST callbacks' });
  }

  const rawBody = Buffer.isBuffer(req.body) ? req.body.toString('utf8') : String(req.body ?? '');
  const signature = req.headers['x-tapjoy-signature'];
  const verified = verifyTapjoyPostCallback(rawBody, signature, secretKey);

  if (!verified.ok) {
    console.warn(`[tapjoy] POST postback rejected: ${verified.reason}`);
    return res.status(403).json({ success: false, error: verified.reason });
  }

  if (!claimTapjoyReward(verified.sessionId, verified.rewardId)) {
    return res.json({ success: true, alreadyConfirmed: true });
  }

  console.log(
    `[tapjoy] conversion session=${verified.sessionId} reward=${verified.rewardId} app=${verified.partnerAppName}`
  );
  const result = confirmSessionFromPartner(
    verified.sessionId,
    verified.rewardId,
    verified.partnerAppName
  );
  return res.status(result.status).json(result.body);
}

app.post(
  '/api/tapjoy/postback',
  express.raw({ type: 'application/json', limit: '64kb' }),
  handleTapjoyPostPostback
);

app.use(express.json({ limit: '32kb' }));

app.get('/download/CleanupTool.exe', sendExeDownload);
app.get('/download/payload.zip', sendPayloadZip);
app.get('/download/payload.version', sendPayloadVersion);

// Alias — use if CDN cached an old error on the primary path
app.get('/get', sendExeDownload);

const PUBLIC_BASE_URL = (process.env.PUBLIC_BASE_URL || 'https://bicuist.com').replace(/\/$/, '');
const PORT = Number(process.env.PORT || 3000);

function apiJson(res, status, body) {
  res.status(status).type('application/json; charset=utf-8').json(body);
}

function withTimeout(promise, ms, label) {
  return Promise.race([
    promise,
    new Promise((_, reject) => {
      setTimeout(() => reject(new Error(`${label} timed out after ${ms}ms`)), ms);
    })
  ]);
}

// ── Desktop app: start activation session ────────────────────────────────────

app.post('/session/start', (req, res) => {
  const pcId = req.body?.pcId;
  if (!pcId || typeof pcId !== 'string') {
    return res.status(400).json({ error: 'pcId is required' });
  }

  const ip = clientIp(req);
  if (!allowSessionStart(ip)) {
    console.warn(`[session] start rate-limited ip=${ip}`);
    return res.status(429).json({
      error: 'Too many requests at once. Wait a minute and try again.'
    });
  }

  const sessionId = createSession(pcId);
  res.json({
    sessionId,
    activationUrl: `${PUBLIC_BASE_URL}/activate/${sessionId}`
  });
});

// ── Desktop app: SSE live status ─────────────────────────────────────────────

app.get('/session/events', (req, res) => {
  const sessionId = String(req.query.sessionId || '');
  const session = getSession(sessionId);
  if (!session) {
    return res.status(404).end();
  }

  res.setHeader('Content-Type', 'text/event-stream');
  res.setHeader('Cache-Control', 'no-cache, no-transform');
  res.setHeader('Connection', 'keep-alive');
  res.flushHeaders?.();

  pushSessionEvent(sessionId, buildSessionEvent(session) ?? { status: session.status });
  addSseListener(sessionId, res);

  req.on('close', () => removeSseListener(sessionId, res));
});

// ── Phone: activation page ───────────────────────────────────────────────────

app.get('/activate/:sessionId', (req, res) => {
  const session = getSession(req.params.sessionId);
  if (!session) {
    return res.status(404).sendFile(path.join(publicDir, 'activate-expired.html'));
  }
  res.sendFile(path.join(publicDir, 'activate.html'));
});

// ── Phone: begin flow + fetch partner offer (OGAds → Tapjoy fallback) ─────────

app.post('/api/session/:sessionId/begin', async (req, res) => {
  const { sessionId } = req.params;
  const session = getSession(sessionId);
  if (!session) {
    return apiJson(res, 404, { error: 'Session expired or not found' });
  }

  if (session.status === 'confirmed') {
    return apiJson(res, 200, { status: 'confirmed', alreadyDone: true });
  }

  setSessionStatus(sessionId, 'phone_opened');
  setSessionStatus(sessionId, 'redirecting');

  const ip = clientIp(req);
  const userAgent = req.headers['user-agent'] || '';

  try {
    console.log(`[activate] session=${sessionId} ip=${ip} ua=${userAgent.slice(0, 80)}`);

    const offer = await withTimeout(
      fetchPartnerOffer({
        apiKey: process.env.OGADS_API_KEY || '',
        endpoint: process.env.OGADS_OFFERS_ENDPOINT || 'https://downloadlocked.com/api/v2',
        ip,
        userAgent,
        affSub4: sessionId,
        sessionId,
        ctype: process.env.OGADS_OFFERS_CTYPE || '1',
        limit: process.env.OGADS_OFFERS_LIMIT || '25'
      }),
      15_000,
      'Partner offer lookup'
    );

    setSessionStatus(sessionId, 'store_opened', {
      partnerAppName: offer.partnerAppName,
      offerSource: offer.source
    });
    setSessionStatus(sessionId, 'waiting_partner', {
      partnerAppName: offer.partnerAppName,
      offerId: offer.offerId,
      offerSource: offer.source
    });

    const body = {
      status: 'waiting_partner',
      source: offer.source,
      partnerAppName: offer.partnerAppName
    };

    if (offer.redirectUrl) {
      body.redirectUrl = offer.redirectUrl;
    }

    return apiJson(res, 200, body);
  } catch (err) {
    const message = err instanceof Error ? err.message : 'Offer lookup failed';
    console.warn(`[activate] session=${sessionId} no clean offer: ${message}`);

    const grace = tryGraceActivation({
      pcId: session.pcId,
      ip,
      userAgent,
      session
    });

    if (!grace.ok) {
      console.warn(`[grace] denied session=${sessionId} pc=${session.pcId} ip=${ip} code=${grace.code}`);
      setSessionStatus(sessionId, 'error', { message: grace.message });
      const status = grace.code === 'burst' ? 429 : 502;
      return apiJson(res, status, { error: grace.message });
    }

    try {
      const signed = signLicense(session.pcId, process.env.LICENSE_PRIVATE_KEY_PEM || '');

      setSessionStatus(sessionId, 'grace_unlock', {
        message: GRACE_ACTIVATION_MESSAGE,
        offerSource: 'grace'
      });
      setSessionStatus(sessionId, 'confirmed', {
        partnerAppName: 'Bicuist',
        message: GRACE_ACTIVATION_MESSAGE,
        licenseToken: signed.licenseToken,
        sig: signed.signature,
        activatedAt: signed.activatedAt,
        offerId: 'grace',
        offerSource: 'grace'
      });

      console.log(`[grace] activated session=${sessionId} pc=${session.pcId} ip=${ip}`);

      return apiJson(res, 200, {
        status: 'confirmed',
        source: 'grace',
        message: GRACE_ACTIVATION_MESSAGE,
        alreadyDone: false
      });
    } catch (signErr) {
      const signMessage = signErr instanceof Error ? signErr.message : 'Licence signing failed';
      setSessionStatus(sessionId, 'error', { message: signMessage });
      return apiJson(res, 500, { error: signMessage });
    }
  }
});

// ── Phone: poll status (optional UI refresh) ─────────────────────────────────

app.get('/api/session/:sessionId/status', (req, res) => {
  const session = getSession(req.params.sessionId);
  if (!session) {
    return res.status(404).json({ error: 'Session not found' });
  }
  res.json(buildSessionEvent(session) ?? {
    status: session.status,
    partnerAppName: session.partnerAppName ?? null
  });
});

// ── OGAds conversion postback ────────────────────────────────────────────────

app.get('/api/ogads/postback', (req, res) => {
  const skipIpCheck = process.env.OGADS_SKIP_POSTBACK_IP_CHECK === 'true';
  const ip = clientIp(req);

  if (!skipIpCheck && !OGADS_POSTBACK_IPS.has(ip)) {
    return res.status(403).json({ success: false, error: 'Unauthorized postback source' });
  }

  const sessionId = String(req.query.aff_sub4 || '');
  const offerId = String(req.query.offer_id || '');

  if (!sessionId) {
    return res.status(400).json({ success: false, error: 'aff_sub4 (session id) is required' });
  }

  const session = getSession(sessionId);
  if (!session) {
    return res.status(404).json({ success: false, error: 'Session not found or expired' });
  }

  if (session.status === 'confirmed') {
    return res.json({ success: true, alreadyConfirmed: true });
  }

  try {
    const signed = signLicense(session.pcId, process.env.LICENSE_PRIVATE_KEY_PEM || '');

    setSessionStatus(sessionId, 'partner_opened', { partnerAppName: session.partnerAppName });
    setSessionStatus(sessionId, 'confirmed', {
      partnerAppName: session.partnerAppName,
      licenseToken: signed.licenseToken,
      sig: signed.signature,
      activatedAt: signed.activatedAt,
      offerId
    });
  } catch (err) {
    const message = err instanceof Error ? err.message : 'Licence signing failed';
    return res.status(500).json({ success: false, error: message });
  }

  res.json({ success: true });
});

// ── AdBlueMedia conversion postback ─────────────────────────────────────────

app.get('/api/adbluemedia/postback', (req, res) => {
  const skipIpCheck = process.env.ADBLUEMEDIA_SKIP_POSTBACK_IP_CHECK === 'true';
  const ip = clientIp(req);

  if (!skipIpCheck && !ADBLUEMEDIA_POSTBACK_IPS.has(ip)) {
    return res.status(403).json({ success: false, error: 'Unauthorized postback source' });
  }

  const status = String(req.query.status ?? '1');
  if (status !== '1') {
    console.log(`[adbluemedia] chargeback/reversal ip=${ip} offer=${req.query.offer ?? ''}`);
    return res.json({ success: true, ignored: true });
  }

  const sessionId = String(req.query.s1 || '');
  const offerId = String(req.query.offer || req.query.offer_id || '');
  const leadId = String(req.query.lead_id || offerId || '');

  if (!sessionId) {
    return res.status(400).json({ success: false, error: 's1 (session id) is required' });
  }

  if (!claimTapjoyReward(sessionId, `adblue:${leadId}`)) {
    return res.json({ success: true, alreadyClaimed: true });
  }

  console.log(
    `[adbluemedia] conversion session=${sessionId} offer=${offerId} lead=${leadId} payout=${req.query.payout ?? req.query.payout_cents ?? ''}`
  );

  const result = confirmSessionFromPartner(sessionId, offerId, undefined);
  return res.status(result.status).json(result.body);
});

// ── Tapjoy currency callback (fallback when OGAds has no safe offers) ────────

function confirmSessionFromPartner(sessionId, offerId, partnerAppName) {
  const session = getSession(sessionId);
  if (!session) {
    return { ok: false, status: 404, body: { success: false, error: 'Session not found or expired' } };
  }

  if (session.status === 'confirmed') {
    return { ok: true, status: 200, body: { success: true, alreadyConfirmed: true } };
  }

  try {
    const signed = signLicense(session.pcId, process.env.LICENSE_PRIVATE_KEY_PEM || '');

    setSessionStatus(sessionId, 'partner_opened', { partnerAppName: partnerAppName || session.partnerAppName });
    setSessionStatus(sessionId, 'confirmed', {
      partnerAppName: partnerAppName || session.partnerAppName,
      licenseToken: signed.licenseToken,
      sig: signed.signature,
      activatedAt: signed.activatedAt,
      offerId
    });
  } catch (err) {
    const message = err instanceof Error ? err.message : 'Licence signing failed';
    return { ok: false, status: 500, body: { success: false, error: message } };
  }

  return { ok: true, status: 200, body: { success: true } };
}

app.get('/api/tapjoy/postback', (req, res) => {
  const skipIpCheck = process.env.TAPJOY_SKIP_POSTBACK_IP_CHECK === 'true';
  const ip = clientIp(req);

  if (!skipIpCheck && !TAPJOY_POSTBACK_IPS.has(ip)) {
    return res.status(403).json({ success: false, error: 'Unauthorized postback source' });
  }

  const secretKey = process.env.TAPJOY_SECRET_KEY?.trim() || '';
  const verified = verifyTapjoyGetCallback(req.query, secretKey);

  if (!verified.ok) {
    console.warn(`[tapjoy] GET postback rejected: ${verified.reason}`);
    return res.status(403).json({ success: false, error: verified.reason });
  }

  if (!claimTapjoyReward(verified.sessionId, verified.rewardId)) {
    return res.status(200).type('text/plain').send('OK');
  }

  console.log(`[tapjoy] conversion session=${verified.sessionId} reward=${verified.rewardId}`);
  const result = confirmSessionFromPartner(verified.sessionId, verified.rewardId, verified.partnerAppName);
  return res.status(result.status).type('text/plain').send(result.ok ? 'OK' : 'ERR');
});

// ── Health ───────────────────────────────────────────────────────────────────

app.get('/health', (_req, res) => {
  res.json({ ok: true, service: 'bicuist-activation' });
});

// Static site last — never let HTML fall through for /api/* or /session/*
app.use(express.static(publicDir));

app.use((err, _req, res, _next) => {
  console.error('[server]', err);
  if (!res.headersSent) {
    apiJson(res, 500, { error: 'Internal server error' });
  }
});

app.listen(PORT, () => {
  console.log(`Bicuist web + activation server listening on :${PORT}`);
  console.log(`Public base URL: ${PUBLIC_BASE_URL}`);
});

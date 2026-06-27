import { fetchBestOffer as fetchOgadsOffer } from './ogads.js';
import { fetchBestOffer as fetchAdBlueOffer, isAdBlueMediaConfigured } from './adbluemedia.js';

/**
 * Partner offer chain — verified Play Store / App Store installs only.
 * If nothing passes our rules, the server grants a grace activation (see graceActivation.js).
 */
export async function fetchPartnerOffer(opts) {
  const { sessionId, ...ogadsOpts } = opts;
  const shared = { ip: ogadsOpts.ip, userAgent: ogadsOpts.userAgent, sessionId };

  let lastError = 'No verified partner app is available for your region right now.';

  try {
    const offer = await fetchOgadsOffer(ogadsOpts);
    return { source: 'ogads', ...offer };
  } catch (err) {
    lastError = err instanceof Error ? err.message : String(err);
    console.warn(`[offers] OGAds empty for session=${sessionId}: ${lastError}`);
  }

  if (isAdBlueMediaConfigured()) {
    try {
      const offer = await fetchAdBlueOffer(shared);
      return { source: 'adbluemedia', ...offer };
    } catch (err) {
      lastError = err instanceof Error ? err.message : String(err);
      console.warn(`[offers] AdBlueMedia empty for session=${sessionId}: ${lastError}`);
    }
  }

  throw new Error(lastError);
}

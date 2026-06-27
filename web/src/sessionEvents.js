/**
 * Full SSE payload — includes licence fields when session is already confirmed
 * (fixes desktop missing tokens if phone finished before SSE connected).
 */
export function buildSessionEvent(session) {
  if (!session) return null;

  /** @type {Record<string, unknown>} */
  const event = {
    status: session.status,
    partnerAppName: session.partnerAppName ?? null,
    message: session.message ?? null,
    offerSource: session.offerSource ?? null
  };

  if (session.status === 'confirmed') {
    event.licenseToken = session.licenseToken ?? null;
    event.sig = session.sig ?? null;
    event.activatedAt = session.activatedAt ?? null;
  }

  return event;
}

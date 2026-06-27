import dotenv from 'dotenv';
import { fetchPartnerOffer } from '../src/partnerOffers.js';

dotenv.config();

const ua = 'Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120.0.0.0 Mobile Safari/537.36';
const ip = process.argv[2] || '105.71.1.1';
const sessionId = 'testsession1234567890';

process.env.OGADS_OFFERWALL_BASE_URL = process.env.OGADS_OFFERWALL_BASE_URL || 'https://offers.bicuist.com';

try {
  const offer = await fetchPartnerOffer({
    apiKey: process.env.OGADS_API_KEY,
    endpoint: process.env.OGADS_OFFERS_ENDPOINT,
    ip,
    userAgent: ua,
    affSub4: sessionId,
    sessionId
  });
  console.log('RESULT:', JSON.stringify(offer, null, 2));
} catch (e) {
  console.error('FAILED:', e.message);
  process.exit(1);
}

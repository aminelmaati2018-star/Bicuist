import dotenv from 'dotenv';
import { fetchBestOffer, filterAppStoreCandidates, validateOfferRedirect } from '../src/ogads.js';

dotenv.config();

const ua = 'Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120.0.0.0 Mobile Safari/537.36';
const apiKey = process.env.OGADS_API_KEY;
const endpoint = process.env.OGADS_OFFERS_ENDPOINT;

const sampleRegions = [
  ['Morocco', '105.71.1.1'],
  ['USA', '8.8.8.8'],
  ['UK', '81.2.69.142'],
  ['Germany', '217.160.0.1'],
  ['Brazil', '200.160.2.3'],
  ['India', '103.21.244.0']
];

async function testRegion(label, ip) {
  const params = new URLSearchParams({ ip, user_agent: ua, aff_sub4: 'test', limit: '50', ctype: '1' });
  const resp = await fetch(`${endpoint}?${params}`, { headers: { Authorization: `Bearer ${apiKey}` } });
  const raw = (await resp.json()).offers || [];
  const filtered = filterAppStoreCandidates(raw, ua);

  console.log(`\n=== ${label} (${ip}) ===`);
  console.log(`raw=${raw.length} filtered=${filtered.length}`);

  for (const o of filtered.slice(0, 5)) {
    const v = await validateOfferRedirect(o.link, ua);
    console.log(`  ${v.ok ? 'VERIFIED' : 'BLOCKED'} ${o.name_short || o.name} (${v.reason || v.storeUrl?.slice(0, 60) || 'ok'})`);
  }

  try {
    const offer = await fetchBestOffer({ apiKey, endpoint, ip, userAgent: ua, affSub4: 'test' });
    console.log('BEST:', offer.partnerAppName);
    return true;
  } catch (e) {
    console.log('NO SAFE OFFER:', e.message);
    return false;
  }
}

const customIp = process.argv[2];
if (customIp) {
  await testRegion('custom', customIp);
} else {
  let ok = 0;
  for (const [label, ip] of sampleRegions) {
    if (await testRegion(label, ip)) ok++;
  }
  console.log(`\n${ok}/${sampleRegions.length} regions have a verified store offer`);
}

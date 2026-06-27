import dotenv from 'dotenv';
dotenv.config();

const ua = 'Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120.0.0.0 Mobile Safari/537.36';
const apiKey = process.env.OGADS_API_KEY;
const endpoint = process.env.OGADS_OFFERS_ENDPOINT;

const params = new URLSearchParams({ ip: '8.8.8.8', user_agent: ua, aff_sub4: 'test', limit: '5', ctype: '1' });
const resp = await fetch(`${endpoint}?${params}`, { headers: { Authorization: `Bearer ${apiKey}` } });
const offers = (await resp.json()).offers || [];

for (const o of offers) {
  const r = await fetch(o.link, { redirect: 'follow', headers: { 'User-Agent': ua } });
  const html = await r.text();
  console.log('\n===', o.name_short, '===');
  console.log('final url:', r.url.slice(0, 100));
  console.log('play store in page:', /play\.google\.com\/store\/apps/i.test(html));
  console.log('apk in page:', /\.apk|tgx_|package-archive/i.test(html));
  const storeLinks = [...html.matchAll(/https:\/\/play\.google\.com\/store\/apps\/details\?id=[^"'\\s]+/g)].map((m) => m[0]);
  if (storeLinks.length) console.log('store links:', storeLinks.slice(0, 3));
}

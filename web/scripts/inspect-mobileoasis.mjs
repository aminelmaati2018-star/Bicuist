import dotenv from 'dotenv';
dotenv.config();

const ua = 'Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120.0.0.0 Mobile Safari/537.36';
const apiKey = process.env.OGADS_API_KEY;
const endpoint = process.env.OGADS_OFFERS_ENDPOINT;
const params = new URLSearchParams({ ip: '8.8.8.8', user_agent: ua, aff_sub4: 'test', limit: '3', ctype: '1' });
const resp = await fetch(`${endpoint}?${params}`, { headers: { Authorization: `Bearer ${apiKey}` } });
const offer = (await resp.json()).offers[2];
const r = await fetch(offer.link, { redirect: 'follow', headers: { 'User-Agent': ua } });
const html = await r.text();
console.log('offer:', offer.name_short);
console.log('final:', r.url);
const patterns = [
  /play\.google\.com[^"'\\s]*/gi,
  /market:\/\/[^"'\\s]*/gi,
  /intent:[^"'\\s]*/gi,
  /location\.(?:href|replace)[^;]{0,120}/gi,
  /window\.open\([^)]{0,120}/gi
];
for (const p of patterns) {
  const m = html.match(p);
  if (m) console.log(p, m.slice(0, 5));
}
console.log('snippet:', html.slice(0, 1500));

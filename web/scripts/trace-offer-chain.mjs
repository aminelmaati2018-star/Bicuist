const ua = process.argv[2] || 'Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120.0.0.0 Mobile Safari/537.36';
const startUrl = process.argv[3];

async function fullTrace(url, max = 15) {
  let cur = url;
  for (let i = 0; i < max; i++) {
    const r = await fetch(cur, { redirect: 'manual', headers: { 'User-Agent': ua, Accept: 'text/html,*/*' } });
    const loc = r.headers.get('location');
    const ct = r.headers.get('content-type') || '';
    console.log(`${i} ${r.status} ${cur.slice(0, 100)}`);
    if (ct) console.log(`   ct: ${ct.split(';')[0]}`);
    if (/play\.google\.com|apps\.apple\.com/.test(cur)) {
      console.log('   ** OFFICIAL STORE **');
      return 'store';
    }
    if (/\.apk/i.test(cur) || ct.includes('package-archive')) {
      console.log('   ** APK DOWNLOAD **');
      return 'apk';
    }
    if (r.status === 200 && ct.includes('text/html')) {
      const html = await r.text();
      const storeMatch = html.match(/https:\/\/play\.google\.com\/store\/apps[^"'\\s]+/);
      if (storeMatch) {
        console.log(`   ** STORE IN HTML: ${storeMatch[0].slice(0, 80)} **`);
        return 'store-in-html';
      }
      if (/\.apk|tgx_|package-archive/i.test(html)) {
        console.log('   ** APK SIGNAL IN HTML **');
        return 'apk-in-html';
      }
    }
    if (!loc || r.status < 300 || r.status >= 400) return `done-${r.status}`;
    cur = loc.startsWith('http') ? loc : new URL(loc, cur).href;
  }
  return 'max-hops';
}

if (startUrl) {
  await fullTrace(startUrl);
}

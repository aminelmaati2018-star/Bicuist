import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';

const env = fs.readFileSync(new URL('../.env', import.meta.url), 'utf8');
const match = env.match(/LICENSE_PRIVATE_KEY_PEM="([\s\S]*?)"/);
if (!match) {
  console.error('LICENSE_PRIVATE_KEY_PEM not found in .env');
  process.exit(1);
}

const pem = match[1].replace(/\\n/g, '\n');
const priv = crypto.createPrivateKey(pem);
const pub = crypto.createPublicKey(priv);
const derived = Buffer.from(pub.export({ type: 'spki', format: 'der' })).toString('base64');

const appsettingsPath = new URL(
  '../../src/CleanupTool.App/appsettings.json',
  import.meta.url
);
const appsettings = JSON.parse(fs.readFileSync(appsettingsPath, 'utf8'));
const embedded = appsettings.Activation.PublicKeyBase64;

console.log('embedded_pubkey=' + embedded);
console.log('derived_pubkey=' + derived);
console.log('match=' + (embedded === derived));

const licPath = path.join(
  process.env.ProgramData || 'C:\\ProgramData',
  'Bicuist',
  'license.json'
);
if (fs.existsSync(licPath)) {
  const lic = JSON.parse(fs.readFileSync(licPath, 'utf8'));
  const payload = Buffer.from(`${lic.pcId}|${lic.token}|${lic.activatedAt}`, 'utf8');
  const sig = Buffer.from(lic.sig, 'base64');
  console.log('license_sig_with_derived=' + crypto.verify('sha256', payload, pub, sig));
  console.log('license_sig_with_embedded=' + crypto.verify(
    'sha256',
    payload,
    crypto.createPublicKey({ key: Buffer.from(embedded, 'base64'), format: 'der', type: 'spki' }),
    sig
  ));
}

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const licPath = process.argv[2];
if (!licPath) {
  console.log('NODE_VERIFY=fail reason=no_path');
  process.exit(1);
}

const envPath = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', '.env');
const env = fs.readFileSync(envPath, 'utf8');
const match = env.match(/LICENSE_PRIVATE_KEY_PEM="([\s\S]*?)"/);
if (!match) {
  console.log('NODE_VERIFY=fail reason=no_key');
  process.exit(1);
}

const pem = match[1].replace(/\\n/g, '\n');
const pub = crypto.createPublicKey(crypto.createPrivateKey(pem));
const lic = JSON.parse(fs.readFileSync(licPath, 'utf8'));
const payload = Buffer.from(`${lic.pcId}|${lic.token}|${lic.activatedAt}`, 'utf8');
const sig = Buffer.from(lic.sig, 'base64');
const ieee = crypto.verify('sha256', payload, { key: pub, dsaEncoding: 'ieee-p1363' }, sig);
const der = crypto.verify('sha256', payload, pub, sig);
console.log(`NODE_VERIFY=${ieee || der ? 'ok' : 'fail'}`);

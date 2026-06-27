import { generateKeyPair } from '../src/license.js';

const { privateKeyPem, publicKeyBase64 } = generateKeyPair();

console.log('');
console.log('=== Bicuist licence signing keys (ECDSA P-256) ===');
console.log('');
console.log('1) Add to web/.env (NEVER commit this file):');
console.log('');
console.log('LICENSE_PRIVATE_KEY_PEM="' + privateKeyPem.trim().replace(/\n/g, '\\n') + '"');
console.log('');
console.log('2) Set on the desktop app at deploy time (public key only):');
console.log('');
console.log('   BICUIST_ACTIVATION_PUBKEY=' + publicKeyBase64);
console.log('');
console.log('   Or Activation:PublicKeyBase64 in appsettings.Production.json');
console.log('');

import crypto from 'node:crypto';

/**
 * Signs licence payload the same way CleanupTool.App LicenseService verifies:
 * payload = `${pcId}|${token}|${activatedAtIso}`
 */
export function signLicense(pcId, privateKeyPem) {
  const pem = (privateKeyPem ?? '').replace(/\\n/g, '\n').trim();
  if (!pem.includes('BEGIN')) {
    throw new Error('LICENSE_PRIVATE_KEY_PEM is not configured');
  }

  const licenseToken = crypto.randomUUID();
  const activatedAt = new Date().toISOString();
  const payload = `${pcId}|${licenseToken}|${activatedAt}`;
  const privateKey = crypto.createPrivateKey(pem);
  const signature = crypto.sign('sha256', Buffer.from(payload, 'utf8'), {
    key: privateKey,
    dsaEncoding: 'ieee-p1363'
  });

  return {
    licenseToken,
    activatedAt,
    signature: signature.toString('base64')
  };
}

export function generateKeyPair() {
  const { publicKey, privateKey } = crypto.generateKeyPairSync('ec', {
    namedCurve: 'prime256v1'
  });

  const publicKeySpki = publicKey.export({ type: 'spki', format: 'der' });
  const privateKeyPem = privateKey.export({ type: 'pkcs8', format: 'pem' });

  return {
    privateKeyPem,
    publicKeyBase64: Buffer.from(publicKeySpki).toString('base64')
  };
}

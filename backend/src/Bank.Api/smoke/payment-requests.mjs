import assert from 'node:assert/strict';
import { createHash, createHmac, randomInt, randomUUID } from 'node:crypto';
import { setTimeout as delay } from 'node:timers/promises';

const origin = new URL(process.env.BANK_SMOKE_ORIGIN ?? 'https://localhost:7003');
assert.equal(origin.protocol, 'https:');
assert.ok(['localhost', '127.0.0.1', '[::1]'].includes(origin.hostname), 'Run only against a local Bank API.');
const secret = process.env.BANK_SMOKE_HMAC_SECRET;
assert.ok(secret, 'Set BANK_SMOKE_HMAC_SECRET to the local Bank API HMAC secret.');

const route = '/api/payment-requests';
const startedAt = Date.now();
const fixture = {
  bankMerchantId: 'ACQ-MRC-0001',
  amount: 123.45,
  currency: 'EUR',
  stan: String(randomInt(0, 1_000_000)).padStart(6, '0'),
  pspTimestamp: new Date(startedAt).toISOString(),
  expiresAt: new Date(startedAt + 15 * 60_000).toISOString(),
  returnUrl: `https://localhost:4202/checkout/${randomUUID()}/result`
};

async function request(path, { payload, sign = false } = {}) {
  const method = payload ? 'POST' : 'GET';
  const body = typeof payload === 'string' ? payload : payload ? JSON.stringify(payload) : undefined;
  const headers = {};
  if (payload) headers['Content-Type'] = 'application/json';
  if (sign) {
    const timestamp = String(Math.floor(Date.now() / 1_000));
    const bodyHash = createHash('sha256').update(body ?? '').digest('hex');
    const canonical = [timestamp, method, path, bodyHash].join('\n');
    headers['X-Timestamp'] = timestamp;
    headers['X-Signature'] = createHmac('sha256', secret).update(canonical).digest('base64');
  }
  const response = await fetch(new URL(path, origin), {
    method, headers, body, signal: AbortSignal.timeout(10_000)
  });
  return {
    status: response.status,
    data: await response.json(),
    location: response.headers.get('location'),
    cacheControl: response.headers.get('cache-control')
  };
}

const create = (payload = fixture) => request(route, { payload, sign: true });
function query(input) {
  const { bankMerchantId, stan, pspTimestamp } = input;
  return `${route}/status?${new URLSearchParams({ bankMerchantId, stan, pspTimestamp })}`;
}

const unsigned = await request(route, { payload: fixture });
assert.equal(unsigned.status, 401);
assert.equal(unsigned.data.code, 'SIGNATURE_MISSING');

const unknownMerchant = await create({ ...fixture, bankMerchantId: 'UNKNOWN-MERCHANT' });
assert.equal(unknownMerchant.status, 400);
assert.equal(unknownMerchant.data.code, 'VALIDATION_FAILED');
const wrongPath = await create({ ...fixture, returnUrl: 'https://localhost:4202/other/result' });
assert.equal(wrongPath.status, 400);

const parallel = await Promise.all(Array.from({ length: 6 }, () => create()));
assert.deepEqual(parallel.map(response => response.status).sort(), [200, 200, 200, 200, 200, 201]);
const created = parallel.find(response => response.status === 201);
const { paymentId, paymentUrl, expiresAt } = created.data;
for (const response of parallel) assert.deepEqual(response.data, created.data);
assert.equal(new URL(created.location, origin).pathname, `${route}/${paymentId}`);
assert.equal(paymentUrl, `https://localhost:4203/pay/${paymentId}`);
assert.ok(Date.parse(expiresAt) >= startedAt + 600_000 && Date.parse(expiresAt) <= Date.now() + 600_000);

const conflict = await create({ ...fixture, amount: 124.45 });
assert.equal(conflict.status, 409);
assert.equal(conflict.data.code, 'DUPLICATE_ORDER');
const status = await request(query(fixture), { sign: true });
assert.equal(status.status, 200);
assert.match(status.cacheControl, /(?:^|,\s*)no-store(?:\s*,|$)/);
assert.equal(status.data.status, 'CREATED');
assert.equal(status.data.paymentId, paymentId);
const form = await request(`${route}/${paymentId}`);
assert.equal(form.status, 200);
assert.match(form.cacheControl, /(?:^|,\s*)no-store(?:\s*,|$)/);
assert.equal(form.data.amount, 123.45);
assert.equal(form.data.amountDecimal, '123.45');
assert.equal(form.data.currency, 'EUR');
assert.deepEqual(form.data.acceptedSchemes, ['VISA', 'MASTERCARD', 'DINACARD']);

const short = {
  ...fixture,
  pspTimestamp: new Date().toISOString(),
  expiresAt: new Date(Date.now() + 4_000).toISOString()
};
const shortLived = await create(short);
assert.equal(shortLived.status, 201);
assert.notEqual(shortLived.data.paymentId, paymentId);
assert.equal(Date.parse(shortLived.data.expiresAt), Date.parse(short.expiresAt));
await delay(Math.max(0, Date.parse(short.expiresAt) - Date.now()) + 200);
const expired = await request(`${route}/${shortLived.data.paymentId}`);
assert.equal(expired.status, 410);
assert.equal(expired.data.code, 'PAYMENT_URL_EXPIRED');
assert.equal((await request(query(short), { sign: true })).data.status, 'EXPIRED');

const maximum = '9999999999999999.99';
const preciseFixture = JSON.stringify({ ...fixture, pspTimestamp: new Date().toISOString() })
  .replace('"amount":123.45', `"amount":${maximum}`);
const precise = await create(preciseFixture);
assert.equal(precise.status, 201);
const preciseForm = await request(`${route}/${precise.data.paymentId}`);
assert.equal(preciseForm.status, 200);
assert.equal(preciseForm.data.amountDecimal, maximum);

console.log('PASS: HMAC, invalid merchant/return URL, parallel replay, conflict, status, exact form amount, and expiry.');

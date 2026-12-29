import { explain } from './i18n.js';
import { session } from './session.js';

/** Why a request was refused. The code says what the user is told, in their own language. */
export class ApiError extends Error {
  constructor(code, { detail, status, errors = {} } = {}) {
    super(explain({ code, message: detail }));
    this.status = status;
    this.fields = errors;
  }
}

/** Names one intended payment. However often it is sent, the server carries it out once. */
export const newIdempotencyKey = () =>
  Array.from(crypto.getRandomValues(new Uint8Array(16)), (byte) => byte.toString(16).padStart(2, '0')).join('');

/**
 * Sends a request. If the server has too much to do, it turns the request away without having looked at it, and
 * says when to come back. So this comes back, and most of the time the user does not notice anything.
 */
async function fetchPatiently(url, request, attempts = 3) {
  const response = await fetch(url, request);
  if (response.status !== 503 || attempts === 1) return response;

  // Not all at the same moment again, or it would be just as crowded then.
  const seconds = Number(response.headers.get('Retry-After') ?? 1) + Math.random();
  await new Promise((resolve) => { setTimeout(resolve, seconds * 1000); });
  return fetchPatiently(url, request, attempts - 1);
}

async function send(method, path, { body, idempotencyKey } = {}) {
  const { user } = session;
  const headers = {};
  if (body) headers['Content-Type'] = 'application/json';
  if (idempotencyKey) headers['Idempotency-Key'] = idempotencyKey;
  if (user) headers.Authorization = `Bearer ${user.accessToken}`;

  let response;
  try {
    response = await fetchPatiently(`/api/v1${path}`, { method, headers, body: body && JSON.stringify(body) });
  } catch {
    throw new ApiError(idempotencyKey ? 'Network.PaymentUnconfirmed' : 'Network.Unreachable');
  }

  if (response.ok) return [202, 204].includes(response.status) ? null : response.json();

  if (response.status === 401 && user && user === session.user) session.expire();
  if (response.status === 429) throw new ApiError('Network.TooManyAttempts');
  if (response.status === 503) throw new ApiError('Network.Busy');

  // The gateway has lost the service behind it, which may have carried out the payment and only not said so.
  if ([502, 504].includes(response.status) && idempotencyKey) throw new ApiError('Network.PaymentUnconfirmed');

  const problem = await response.json().catch(() => ({}));
  throw new ApiError(problem.code, { ...problem, status: response.status });
}

const query = (parameters) =>
  new URLSearchParams(Object.entries(parameters).filter(([, value]) => value)).toString();

export const api = {
  register: (body) => send('POST', '/auth/register', { body }),
  login: (body) => send('POST', '/auth/login', { body }),

  wallets: () => send('GET', '/wallets'),
  openWallet: (currency) => send('POST', '/wallets', { body: { currency } }),
  statement: (walletId, before) => send('GET', `/wallets/${walletId}/statement?${query({ limit: 10, before })}`),
  startTopUp: (walletId, amount) => send('POST', '/top-ups', { body: { walletId, amount } }),
  topUp: (id) => send('GET', `/top-ups/${encodeURIComponent(id)}`),
  withdraw: (walletId, body, idempotencyKey) =>
    send('POST', `/wallets/${walletId}/withdrawals`, { body, idempotencyKey }),
  transfer: (body, idempotencyKey) => send('POST', '/transfers', { body, idempotencyKey }),
  notifications: () => send('GET', '/notifications'),

  trialBalance: () => send('GET', '/operations/trial-balance'),
  bank: () => send('GET', '/operations/bank'),
  askBank: () => send('POST', '/bank/statement'),
  explain: (reference, note) => send('POST', `/operations/bank/differences/${reference}/explanation`, { body: { note } }),
  transactions: (walletNumber) => send('GET', `/operations/transactions?${query({ limit: 20, walletNumber })}`),
  reverse: (transactionId, reason) =>
    send('POST', `/operations/transactions/${transactionId}/reversal`, { body: { reason } }),
  freeze: (walletNumber) => send('POST', `/operations/wallets/${encodeURIComponent(walletNumber)}/freeze`),
  unfreeze: (walletNumber) => send('POST', `/operations/wallets/${encodeURIComponent(walletNumber)}/unfreeze`),

  cases: () => send('GET', '/risk/cases'),
  decideCase: (caseId, decision) => send('POST', `/risk/cases/${caseId}/${decision}`),
};

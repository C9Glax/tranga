/** Tests of app/utils/appriseUrl.ts, they need no browser. */
import { expect, test } from '@playwright/test';
import { appriseTemplateKeys, buildAppriseUrl } from '../app/utils/appriseUrl';

/** A service as apprise-api describes it, with the fields its templates ask for. */
const service = (templates: string[], lists: string[] = []) => ({
    name: 'Test',
    setupUrl: null,
    schemas: ['test'],
    templates,
    fields: [...new Set(templates.flatMap(appriseTemplateKeys))].map((key) => ({
        key,
        name: key,
        secret: false,
        listDelimiter: lists.includes(key) ? '/' : null,
        choices: null,
        hint: null,
    })),
});

const webhook = service([
    '{schema}://{host}',
    '{schema}://{host}:{port}',
    '{schema}://{user}:{password}@{host}',
    '{schema}://{user}:{password}@{host}:{port}{path}',
]);

test('takes the scheme and trailing slash off a host', () => {
    expect(buildAppriseUrl(webhook, 'test', { host: 'https://example.com/' })).toBe('test://example.com');
});

test('leaves user, password and port out of a template that lists them', () => {
    expect(buildAppriseUrl(webhook, 'test', { host: 'example.com', path: '/a/b/' })).toBe('test://example.com/a/b');
    expect(buildAppriseUrl(webhook, 'test', { host: 'example.com', path: 'a', user: 'me' })).toBe('test://me@example.com/a');
    expect(buildAppriseUrl(webhook, 'test', { host: 'example.com', path: 'a', password: 'pw' })).toBe('test://:pw@example.com/a');
});

test('encodes credentials, but keeps the colon of a token', () => {
    const values = { user: 'a b', password: 'p@ss:/', host: 'example.com' };
    expect(buildAppriseUrl(webhook, 'test', values)).toBe('test://a%20b:p%40ss%3A%2F@example.com');
    expect(buildAppriseUrl(service(['{schema}://{token}']), 'test', { token: '123:ab#' })).toBe('test://123:ab%23');
});

test('separates a path from the values around it', () => {
    const glued = service(['{schema}://{host}{path}{token}']);
    expect(buildAppriseUrl(glued, 'test', { host: 'example.com', path: 'sub', token: 'abc' })).toBe('test://example.com/sub/abc');
});

test('joins the entries of a list', () => {
    const chats = service(['{schema}://{token}/{targets}'], ['targets']);
    expect(buildAppriseUrl(chats, 'test', { token: 'abc', targets: '#general, -100, ' })).toBe('test://abc/%23general/-100');
});

test('builds nothing while a value is missing', () => {
    expect(buildAppriseUrl(webhook, 'test', {})).toBeUndefined();
    expect(buildAppriseUrl(webhook, 'test', { user: 'me' })).toBeUndefined();
    expect(buildAppriseUrl(service(['{schema}://{key}@{token}']), 'test', { token: 'abc' })).toBeUndefined();
});

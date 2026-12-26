import type { ServicesNotificationsAppriseService } from '../api/tranga';

const placeholder = /\{(\w+)\}/g;

/** The fields a URL template asks for. The schema is not one of them, it is a choice of its own. */
export const appriseTemplateKeys = (template: string) =>
    [...template.matchAll(placeholder)].map((match) => match[1]!).filter((key) => key !== 'schema');

/** Whether there is no URL of the service without this field. */
export const isAppriseFieldRequired = (service: ServicesNotificationsAppriseService, key: string) =>
    service.templates.every((template) => appriseTemplateKeys(template).includes(key));

// Apprise does not list every combination of these, although each of them can be left out
const omissible = ['user', 'password', 'port'];

/**
 * Puts the values into the template that has a place for all of them and the fewest places left over.
 * Returns nothing if there is no such template: a value is missing, or two of them exclude each other.
 */
export function buildAppriseUrl(service: ServicesNotificationsAppriseService, schema: string, values: Record<string, string | undefined>) {
    const filled = service.fields.map((field) => field.key).filter((key) => values[key]?.trim());
    const canStayEmpty = (key: string) => omissible.includes(key) && !isAppriseFieldRequired(service, key);
    const [best] = service.templates
        .filter((candidate) => {
            const keys = appriseTemplateKeys(candidate);
            return filled.every((key) => keys.includes(key)) && keys.every((key) => filled.includes(key) || canStayEmpty(key));
        })
        .sort((a, b) => appriseTemplateKeys(a).length - appriseTemplateKeys(b).length);
    if (!best) return undefined;

    const template = appriseTemplateKeys(best)
        .filter((key) => !filled.includes(key))
        .reduce((result, key) => result.replace(`:{${key}}`, '').replace(`{${key}}`, ''), best)
        .replace('://@', '://');

    // what comes before the @ are user and password, which a colon separates
    const credentialsEnd = template.indexOf('@');
    return template.replace(placeholder, (_, key: string, offset: number) => {
        if (key === 'schema') return schema;
        const value = values[key]!.trim();
        if (key === 'host') return value.replace(/^\w+:\/\//, '').replace(/\/+$/, '');

        const encode = (part: string) => {
            const encoded = encodeURIComponent(part);
            return offset < credentialsEnd ? encoded : encoded.replaceAll('%3A', ':');
        };
        const delimiter = service.fields.find((field) => field.key === key)!.listDelimiter;
        if (delimiter) {
            return value
                .split(',')
                .map((entry) => entry.trim())
                .filter(Boolean)
                .map(encode)
                .join(delimiter);
        }
        if (key.endsWith('path')) {
            const path = value.split('/').filter(Boolean).map(encode).join('/');
            // some templates have no slashes around it, e.g. {host}{path}{token}
            const before = template[offset - 1] === '/' ? '' : '/';
            const after = template[offset + key.length + 2] === '{' ? '/' : '';
            return `${before}${path}${after}`;
        }
        return encode(value);
    });
}

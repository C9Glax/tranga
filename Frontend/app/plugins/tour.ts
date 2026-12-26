import type { ComputedRef } from 'vue';
import type { TourStep, UseTourReturn } from '@nuxt/ui/composables';

const SEEN_KEY = 'tranga-tour-first-download-seen';

const TOUR_KEYS = [
    'intro',
    'search-button',
    'use-as-source',
    'go-to-manga',
    'download-language',
    'more-download-links',
    'add-link',
    'match-download-link',
] as const;
type TourKey = (typeof TOUR_KEYS)[number];

/**
 * "Use as Source for Manga", "Go to Manga" and "More Download-Links" only
 * exist as entries inside `ButtonProps[]`/`NavigationMenuItem[]` arrays passed into
 * shared page components (see `Tranga/Page.vue`'s nav items and
 * `Metadata/Page.vue`/`Manga/Page.vue`'s `actions` prop) - a Vue ref can't attach
 * inside a plain data array. "Match" is a real template element but
 * lives inside a `UFieldGroup`, which rounds/joins its children via Tailwind
 * `first:`/`last:`/`only:` selectors keyed off actual DOM sibling position -
 * wrapping it in a ref span would remove it from that sibling set and visibly break
 * the joined-button styling with "Unmatch"/the priority input. All four keep a
 * `class` hook instead and get synced into the same registry as the ref-based
 * targets below.
 */
const SYNCED_CLASS_SELECTORS: Partial<Record<TourKey, string>> = {
    // The empty state of the start page, which the intro points at (it is not a ref-able element: it only exists
    // while the manga list is empty, inside a slot of a shared list component).
    intro: '.tour-intro',
    'use-as-source': '.tour-use-as-source',
    'go-to-manga': '.tour-go-to-manga',
    'more-download-links': '.tour-more-download-links',
    'match-download-link': '.tour-match-download-link',
};

interface FirstDownloadStep extends TourStep {
    key?: TourKey;
    /** i18n key of the title (translated by Tour/Guide.vue) */
    title: string;
    /** i18n key of the text (translated by Tour/Guide.vue) */
    body: string;
    /**
     * Shows a manual "Next step" button alongside "Skip tour" instead of relying
     * solely on the click-delegation advance. Reserved for steps whose action is
     * genuinely optional (e.g. adding a download link is skippable if the user
     * already sees a suitable match from an earlier search) - without it, a user
     * who never performs the pointed-at action would be stuck on that step forever.
     */
    manualNext?: boolean;
    /**
     * Advance when this selector is clicked, rather than when the step's own anchor is.
     * Needed where the thing to click is not a sensible thing to point at: the Install
     * buttons live on virtualised table rows that scroll in and out, so the popover
     * anchors to the stable filter bar above them instead.
     */
    advanceSelector?: string;
    /** Side of the anchor the popover opens on, below it by default. */
    side?: 'top' | 'bottom';
}

interface TourApi {
    tour: UseTourReturn;
    setTourTarget: (key: string, el: HTMLElement | null) => void;
    maybeAutoStart: () => void;
    restart: () => Promise<void>;
    /** True when an earlier step can be shown on the page the user is on right now. */
    canGoBack: ComputedRef<boolean>;
    /** Goes back to the nearest earlier step that can be shown on this page (see `canGoBack`). */
    goBack: () => void;
}

function hasSeenTour(): boolean {
    if (!import.meta.client) return true;
    return localStorage.getItem(SEEN_KEY) === 'true';
}

function markTourSeen(): void {
    if (!import.meta.client) return;
    localStorage.setItem(SEEN_KEY, 'true');
}

/**
 * `useTour` must never be instantiated during SSR - this app is a real SSR Nuxt
 * server behind the YARP gateway, and module/plugin state created there would be
 * shared across every request handled by the same server process. This inert stub
 * keeps `useNuxtApp().$tour` safe to read from any component's top-level
 * `<script setup>` (not just from `onMounted`) regardless of whether that render
 * happens on the server or the client.
 */
function createInertTour(): TourApi {
    return {
        tour: {
            open: ref(false),
            index: ref(0),
            current: computed(() => undefined),
            reference: computed(() => undefined),
            total: computed(() => 0),
            hasNext: computed(() => false),
            hasPrev: computed(() => false),
            start: () => {},
            next: () => {},
            prev: () => {},
            goTo: () => {},
            finish: () => {},
        },
        setTourTarget: () => {},
        maybeAutoStart: () => {},
        restart: async () => {},
        canGoBack: computed(() => false),
        goBack: () => {},
    };
}

export default defineNuxtPlugin({
    name: 'tour',
    setup() {
        if (!import.meta.client) {
            return { provide: { tour: createInertTour() } };
        }

        const targets = reactive<Record<TourKey, HTMLElement | null>>({
            intro: null,
            'search-button': null,
            'use-as-source': null,
            'go-to-manga': null,
            'download-language': null,
            'more-download-links': null,
            'add-link': null,
            'match-download-link': null,
        });

        const setTourTarget = (key: string, el: HTMLElement | null): void => {
            if ((TOUR_KEYS as readonly string[]).includes(key)) targets[key as TourKey] = el;
        };

        // `title` and `body` are i18n keys (tour.steps.*), translated by Tour/Guide.vue when the step is shown, so the
        // tour follows the language the user switches to while it is open.
        const steps: FirstDownloadStep[] = [
            {
                // No `key`: this is an intro step (it has "Let's go" instead of "Skip tour"). It points at the empty state
                // of the start page when there is one, otherwise at the search button, so it never floats attached to nothing.
                target: () => targets.intro ?? targets['search-button'] ?? undefined,
                title: 'tour.steps.intro.title',
                body: 'tour.steps.intro.body',
            },
            {
                key: 'search-button',
                target: () => targets['search-button'] ?? undefined,
                title: 'tour.steps.searchButton.title',
                body: 'tour.steps.searchButton.body',
            },
            {
                key: 'use-as-source',
                target: () => targets['use-as-source'] ?? undefined,
                title: 'tour.steps.useAsSource.title',
                body: 'tour.steps.useAsSource.body',
            },
            {
                key: 'go-to-manga',
                target: () => targets['go-to-manga'] ?? undefined,
                title: 'tour.steps.goToManga.title',
                body: 'tour.steps.goToManga.body',
            },
            // Before the download links: matching one starts the download.
            {
                key: 'download-language',
                target: () => targets['download-language'] ?? undefined,
                title: 'tour.steps.downloadLanguage.title',
                body: 'tour.steps.downloadLanguage.body',
                // keeping the default is fine, and opening the select must not advance: only picking a language does
                manualNext: true,
                advanceSelector: '.tour-download-language-options [role="option"]',
                // the select opens downwards
                side: 'top',
            },
            {
                key: 'more-download-links',
                target: () => targets['more-download-links'] ?? undefined,
                title: 'tour.steps.moreDownloadLinks.title',
                body: 'tour.steps.moreDownloadLinks.body',
            },
            {
                key: 'add-link',
                target: () => targets['add-link'] ?? undefined,
                title: 'tour.steps.addLink.title',
                body: 'tour.steps.addLink.body',
                manualNext: true,
            },
            {
                key: 'match-download-link',
                target: () => targets['match-download-link'] ?? undefined,
                title: 'tour.steps.matchDownloadLink.title',
                body: 'tour.steps.matchDownloadLink.body',
            },
            { title: 'tour.steps.outro.title', body: 'tour.steps.outro.body' },
        ];

        const tour = useTour(steps);

        // Going back: the steps follow what the user does across several pages, and some of what they did cannot be
        // undone (a created manga has no "Use as Source" button anymore). So "back" means the nearest earlier step that
        // can be shown on the page the user is on right now: intro steps always can, the others when their element exists.
        const previousShowable = computed(() => {
            for (let index = tour.index.value - 1; index >= 0; index--) {
                const key = steps[index]?.key;
                if (key === undefined || targets[key] !== null) return index;
            }
            return -1;
        });
        const canGoBack = computed(() => previousShowable.value >= 0);
        const goBack = (): void => {
            if (previousShowable.value >= 0) tour.goTo(previousShowable.value);
        };

        // Keeps the class-selector-only targets in sync with the DOM while the tour
        // is open. Scoped to "open" so it costs nothing the rest of the time, and it
        // only ever writes into the same registry the ref-based targets use - it
        // never decides when to advance a step.
        let observer: MutationObserver | undefined;
        const syncClassTargets = (): void => {
            for (const [key, selector] of Object.entries(SYNCED_CLASS_SELECTORS)) {
                // Some actions (e.g. "More Download-Links") are rendered twice - once
                // as a sidebar nav item, once as a prominent empty-state CTA - both
                // carrying the same class. Anchor the popover to the last match (the
                // CTA, since the sidebar renders first in DOM order) as the more
                // visible target; the click listener below still accepts either.
                const matches = document.querySelectorAll<HTMLElement>(selector);
                const el = matches.length ? matches[matches.length - 1]! : null;
                if (targets[key as TourKey] !== el) targets[key as TourKey] = el;
            }
        };
        watch(tour.open, (open) => {
            if (open) {
                syncClassTargets();
                observer = new MutationObserver(syncClassTargets);
                observer.observe(document.body, { childList: true, subtree: true });
            } else {
                observer?.disconnect();
                observer = undefined;
            }
        });

        // Advances the tour when the user clicks the element the *current* step
        // points at. No wait/timeout is needed even when the next step's target
        // doesn't exist yet (e.g. the user still has to search and pick a result) -
        // `tour.reference` is a computed that reads the registry reactively, so it
        // resolves on its own the moment that target gets registered.
        const currentStepKey = (): TourKey | undefined => (tour.current.value as FirstDownloadStep | undefined)?.key;

        document.addEventListener(
            'click',
            (event) => {
                if (!tour.open.value) return;
                const key = currentStepKey();
                if (!key) return;
                const target = event.target;
                if (!(target instanceof Node)) return;

                // Steps that point at one element but advance on another handle it here,
                // before the anchor-based checks below.
                const advanceSelector = (tour.current.value as FirstDownloadStep | undefined)?.advanceSelector;
                if (advanceSelector) {
                    if (target instanceof Element && target.closest(advanceSelector)) tour.next();
                    return;
                }

                // Class-keyed targets can render more than once (see the sidebar/CTA
                // duplication note above) - accept a click on any matching instance,
                // not just the one currently anchored.
                const selector = SYNCED_CLASS_SELECTORS[key];
                if (selector) {
                    if (target instanceof Element && target.closest(selector)) tour.next();
                    return;
                }

                const el = targets[key];
                if (el && el.contains(target)) tour.next();
            },
            true,
        );

        // The search modal's keyboard shortcut (⌘K / Ctrl K, `UDashboardSearch`'s
        // default `shortcut="meta_k"`) toggles it directly inside that component via
        // its own `defineShortcuts` call, bypassing any click on the search button -
        // the click listener above never sees it. This is the one step whose target
        // has a keyboard trigger, so it gets a matching keydown check here.
        document.addEventListener(
            'keydown',
            (event) => {
                if (!tour.open.value) return;
                if (currentStepKey() !== 'search-button') return;
                if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') tour.next();
            },
            true,
        );

        const maybeAutoStart = (): void => {
            if (hasSeenTour()) return;
            markTourSeen();
            tour.start(0);
        };

        const restart = async (): Promise<void> => {
            if (useRoute().path !== '/') await navigateTo('/');
            await nextTick();
            markTourSeen();
            tour.start(0);
        };

        return { provide: { tour: { tour, setTourTarget, maybeAutoStart, restart, canGoBack, goBack } } };
    },
});

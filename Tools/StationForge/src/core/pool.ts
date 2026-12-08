import { generate, TIER_RANGE } from './generator';
import { overlaps, resolve } from './layout';
import type { Catalog, Layout, Tier } from './types';

/** Everything the game needs to build stations, in one file: no folder listing, stable order. */
export interface StationPool {
  version: 1;
  parts: Catalog['parts'];
  presets: (Layout & { id: string })[];
  /** Grouped by settings.theme then settings.tier; the game picks by index inside a group. */
  stations: Layout[];
}

/** `count` distinct, clean stations per theme and tier. Same input gives the same file. */
export function buildPool(cat: Catalog, presets: StationPool['presets'], count: number): { pool: StationPool; short: string[] } {
  const stations: Layout[] = [];
  const short: string[] = [];
  for (const theme of Object.keys(cat.themes ?? {})) for (const tier of Object.keys(TIER_RANGE) as Tier[]) {
    const seen = new Set<string>();
    for (let seed = 1; seen.size < count && seed <= count * 20; seed++) {
      const lay = generate(cat, seed, { tier, allowAdapters: false, theme });
      const key = JSON.stringify(lay.nodes);
      if (seen.has(key) || lay.nodes.length < TIER_RANGE[tier][0]) continue;
      const { placed, warnings } = resolve(cat, lay);
      if (warnings.length || overlaps(placed).length) continue;
      if (!lay.nodes.some((n) => cat.parts[n.part].category === 'dock')) continue;
      seen.add(key);
      stations.push({ ...lay, name: `${theme}-${tier}-${seed}` });
    }
    if (seen.size < count) short.push(`${theme} ${tier}: ${seen.size}/${count}`);
  }
  return { pool: { version: 1, parts: cat.parts, presets, stations }, short };
}

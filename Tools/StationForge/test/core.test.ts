import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Matrix4, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import { compat, validateCatalog } from '../src/core/catalog';
import { anyOverlap, landingObbs, obbs } from '../src/core/collide';
import { generate, rerollSubtree, ringWheel, TIER_RANGE } from '../src/core/generator';
import { attach, joints, openSockets, overlaps, parseLayout, resolve } from '../src/core/layout';
import { buildPool } from '../src/core/pool';
import { childWorld, socketFrame } from '../src/core/snap';
import type { GenSettings, Layout, Tier } from '../src/core/types';
import { catalog, ROOT, sample } from './helpers';

const world = (m: ReturnType<typeof socketFrame>, v: [number, number, number]) => new Vector3(...v).applyMatrix4(m);

describe('catalog', () => {
  it('has 16 valid parts', () => {
    expect(Object.keys(catalog.parts)).toHaveLength(16);
    expect(validateCatalog(catalog)).toEqual([]);
  });
});

describe('snap', () => {
  it('puts child socket on parent socket with opposite normal, for every compatible pair and roll', () => {
    let pairs = 0;
    const hub = catalog.parts.PART_CORE_HUB_S;
    for (const [pid, part] of Object.entries(catalog.parts)) {
      for (const ps of hub.sockets) for (const cs of part.sockets) {
        if (compat(catalog, ps.type, cs.type) === 'no') continue;
        for (const roll of [0, 90, 180, 270]) {
          const w = childWorld(new (socketFrame(ps).constructor as any)(), ps, cs, roll);
          const p = world(w, cs.pos);
          expect(p.distanceTo(new Vector3(...ps.pos)), `${pid}.${cs.name}`).toBeLessThan(1e-6);
          const n = new Vector3(...cs.normal).transformDirection(w);
          expect(n.dot(new Vector3(...ps.normal))).toBeCloseTo(-1, 6);
          pairs++;
        }
      }
    }
    expect(pairs).toBeGreaterThan(100);
  });
});

describe('presets', () => {
  const files = readdirSync(join(ROOT, 'data', 'layouts')).filter((f) => f.endsWith('.station.json'));

  it.each(files)('%s: every part placed, nothing overlaps or blocks a landing zone', (f) => {
    const lay = parseLayout(catalog, readFileSync(join(ROOT, 'data', 'layouts', f), 'utf8'));
    const { placed, warnings } = resolve(catalog, lay);
    expect(placed.size).toBe(lay.nodes.length);
    expect(warnings.filter((w) => !w.includes('size mismatch'))).toEqual([]);
    expect(overlaps(placed)).toEqual([]);
  });

  it('use all 16 parts', () => {
    const used = new Set(files.flatMap((f) => sample(f).nodes.map((n) => n.part)));
    expect([...used].sort()).toEqual(Object.keys(catalog.parts).sort());
  });

  it('a ring wheel closes: the four arcs and four spokes all meet', () => {
    const { placed } = resolve(catalog, { version: 1, name: '', seed: 0, settings: { tier: 'M', allowAdapters: false }, nodes: ringWheel() });
    // 16 tree joints + 3 spokes touching their arc + the ring seam = 20 joints, 2 sockets each
    expect(joints(placed).sockets.size).toBe(40);
    expect(overlaps(placed)).toEqual([]);
  });

  it('import rejects broken files and accepts a seed-only spec', () => {
    const bad = (o: object) => () => parseLayout(catalog, JSON.stringify(o));
    expect(bad({ version: 2, nodes: [] })).toThrow();
    expect(bad({ version: 1 })).toThrow();
    expect(bad({ version: 1, nodes: [{ id: 'n0', part: 'constructor' }] })).toThrow();
    expect(bad({ version: 1, nodes: [{ id: 'n0', part: 'PART_CORE_HUB_S' }, { id: 'n1', part: 'PART_ARM_TRUSS', parent: 'n0', parentSocket: 'Nope', socket: 'Root' }] })).toThrow(/n1/);
    expect(parseLayout(catalog, '{"version":1,"seed":5,"settings":{"tier":"L","theme":"mining"}}')).toMatchObject({ seed: 5, nodes: [], settings: { tier: 'L', theme: 'mining' } });
  });
});

describe('export pool', () => {
  it('holds distinct clean stations for every theme and tier, byte-identical between runs', () => {
    const { pool, short } = buildPool(catalog, [], 3);
    expect(short).toEqual([]);
    expect(pool.stations).toHaveLength(Object.keys(catalog.themes!).length * 3 * 3);
    expect(new Set(pool.stations.map((s) => s.name)).size).toBe(pool.stations.length);
    for (const s of pool.stations) {
      const { placed, warnings } = resolve(catalog, parseLayout(catalog, JSON.stringify(s)));
      expect([...warnings, ...overlaps(placed)], s.name).toEqual([]);
    }
    expect(JSON.stringify(buildPool(catalog, [], 3).pool)).toBe(JSON.stringify(pool));
  });
});

describe('generator', () => {
  const settings = (tier: Tier, allowAdapters = false): GenSettings => ({ tier, allowAdapters });

  it('is deterministic', () => {
    expect(generate(catalog, 42, settings('M'))).toEqual(generate(catalog, 42, settings('M')));
    expect(generate(catalog, 42, settings('M'))).not.toEqual(generate(catalog, 43, settings('M')));
  });

  it.each(['S', 'M', 'L'] as Tier[])('tier %s: size in range, has dock, resolves clean, no overlaps', (tier) => {
    const [lo, hi] = TIER_RANGE[tier];
    let inRange = 0;
    for (let seed = 1; seed <= 40; seed++) {
      const lay = generate(catalog, seed, settings(tier));
      const { placed, warnings } = resolve(catalog, lay);
      expect(placed.size, `seed ${seed}`).toBe(lay.nodes.length);
      expect(warnings, `seed ${seed}`).toEqual([]);                    // adapters off => no warnings at all
      expect(lay.nodes.some((n) => catalog.parts[n.part].category === 'dock'), `dock seed ${seed}`).toBe(true);
      expect(lay.nodes.length).toBeLessThanOrEqual(hi);
      if (lay.nodes.length >= lo) inRange++;
      expect(overlaps(placed), `seed ${seed}`).toEqual([]);
    }
    expect(inRange).toBeGreaterThanOrEqual(30);
  });

  it.each(Object.keys(catalog.themes!))('theme %s: valid stations in M and L', (theme) => {
    let rings = 0;
    for (let seed = 1; seed <= 20; seed++) for (const tier of ['M', 'L'] as Tier[]) {
      const lay = generate(catalog, seed, { tier, allowAdapters: false, theme });
      const { placed, warnings } = resolve(catalog, lay);
      expect(warnings).toEqual([]);
      expect(overlaps(placed)).toEqual([]);
      expect(lay.nodes.some((n) => catalog.parts[n.part].category === 'dock')).toBe(true);
      if (lay.nodes.some((n) => n.part === 'PART_CORE_RING_SEG')) rings++;
    }
    if (catalog.themes![theme].ring > 0) expect(rings).toBeGreaterThan(0);
  });

  it('respects maxCount and tiers', () => {
    for (let seed = 1; seed <= 40; seed++) {
      const lay = generate(catalog, seed, settings('S'));
      expect(lay.nodes.some((n) => n.part === 'PART_DOCK_HANGAR_L')).toBe(false);
      expect(lay.nodes.filter((n) => n.part === 'PART_CORE_HUB_S').length).toBeLessThanOrEqual(2);
    }
  });

  it('reroll keeps the rest of the layout and changes the subtree', () => {
    const lay: Layout = generate(catalog, 7, settings('M'));
    const id = lay.nodes.find((n) => n.parent && catalog.parts[n.part].sockets.length > 1)?.id ?? 'n0';
    const kept = lay.nodes.filter((n) => n.id !== id && !isUnder(lay, n.id, id));
    const re = rerollSubtree(catalog, lay, id, 1);
    for (const n of kept) expect(re.nodes).toContainEqual(n);
    expect(resolve(catalog, re).warnings).toEqual([]);
    expect(openSockets(re, resolve(catalog, re).placed).length).toBeGreaterThan(0);
  });

  it('keeps the rear of a top-mounted hangar connected when rerolling its branch', () => {
    const layout = sample('MINING_FOUNDRY.station.json');
    for (let salt = 1; salt <= 30; salt++) {
      const rebuilt = rerollSubtree(catalog, layout, 'n1', salt);
      expect(rebuilt.nodes.some((n) => n.parent === 'n1' && n.parentSocket === 'Rear'), `salt ${salt}`).toBe(true);
    }
  });
});

function isUnder(l: Layout, id: string, anc: string): boolean {
  for (let n = l.nodes.find((x) => x.id === id); n?.parent; n = l.nodes.find((x) => x.id === n!.parent)) {
    if (n.parent === anc) return true;
  }
  return false;
}


describe('landing zones', () => {
  const settings = (tier: Tier): GenSettings => ({ tier, allowAdapters: false });
  const blocked = (lay: Layout) => resolve(catalog, lay).warnings.filter((w) => w.includes('landing zone'));

  it('requires a rear connection on hangars and accepts a rear-to-rear pair', () => {
    const hangar = 'PART_DOCK_HANGAR_L';
    const lay: Layout = {
      version: 1, name: 'Hangar pair', seed: 0, settings: settings('M'),
      nodes: [{ id: 'n0', part: hangar }],
    };
    expect(resolve(catalog, lay).warnings).toEqual(['n0: required socket Rear is open']);

    const pair = attach(lay, 'n0', 'Rear', hangar, 'Rear');
    const { placed, warnings } = resolve(catalog, pair);
    expect(warnings).toEqual([]);
    expect(overlaps(placed)).toEqual([]);
    const forward = new Vector3(0, 0, 1).transformDirection(placed.get('n1')!.world);
    expect(forward.z).toBeCloseTo(-1);
  });

  it('generated stations never block a pad or dock approach', () => {
    for (let seed = 1; seed <= 60; seed++) {
      for (const tier of ['S', 'M', 'L'] as Tier[]) {
        expect(blocked(generate(catalog, seed, settings(tier))), `seed ${seed} ${tier}`).toEqual([]);
      }
    }
  });

  it('a pad landing zone overlaps a part above the deck but not one beside it', () => {
    const pad = catalog.parts.PART_DOCK_PAD_S, hub = catalog.parts.PART_CORE_HUB_S;
    const at = (x: number, y: number, z: number) => new Matrix4().makeTranslation(x, y, z);
    const land = landingObbs(pad, new Matrix4());
    expect(anyOverlap(land, obbs(hub, at(0, 50, 20)))).toBe(true);
    expect(anyOverlap(land, obbs(hub, at(100, 0, 20)))).toBe(false);
  });
});

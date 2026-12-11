import { Matrix4 } from 'three';
import { attachSockets, compat, findSocket } from './catalog';
import { anyOverlap, landingObbs, obbs, type Obb } from './collide';
import { descendants, nextId, openSockets, removeSubtree, resolve, type OpenSocket } from './layout';
import { mix, mulberry32 } from './rng';
import { childWorld } from './snap';
import type { Catalog, GenSettings, Layout, LayoutNode, PartDef, ThemeDef, Tier } from './types';

export const TIER_RANGE: Record<Tier, [number, number]> = { S: [8, 14], M: [15, 25], L: [26, 40] };
const MAX_DEPTH = 7;
const ATTEMPTS = 40;

interface Entry { node: LayoutNode; part: PartDef; world: Matrix4; depth: number; boxes: Obb[]; land: Obb[] }

/** Incrementally grows a layout while keeping collision boxes of everything placed. */
class Builder {
  nodes: LayoutNode[] = [];
  placed = new Map<string, Entry>();
  counts: Record<string, number> = {};

  constructor(readonly cat: Catalog, readonly settings: GenSettings) {}

  get theme(): ThemeDef | undefined {
    return this.cat.themes?.[this.settings.theme ?? 'mixed'];
  }

  static from(cat: Catalog, layout: Layout): Builder {
    const b = new Builder(cat, layout.settings);
    const { placed } = resolve(cat, layout);
    for (const n of layout.nodes) {
      const p = placed.get(n.id);
      if (p) b.add(n, p.world, p.depth);
    }
    return b;
  }

  add(node: LayoutNode, world: Matrix4, depth: number): void {
    const part = this.cat.parts[node.part];
    this.nodes.push(node);
    this.placed.set(node.id, { node, part, world, depth, boxes: obbs(part, world), land: landingObbs(part, world) });
    this.counts[node.part] = (this.counts[node.part] ?? 0) + 1;
  }

  /** Add a node of a fixed pattern: position comes from its joint, depth stays 0. */
  addNode(n: LayoutNode): void {
    const parent = n.parent ? this.placed.get(n.parent)! : undefined;
    const world = parent
      ? childWorld(parent.world, findSocket(parent.part, n.parentSocket!)!, findSocket(this.cat.parts[n.part], n.socket!)!, n.roll ?? 0)
      : new Matrix4();
    this.add(n, world, 0);
  }

  hasCategory(c: string): boolean {
    return this.nodes.some((n) => this.cat.parts[n.part].category === c);
  }

  /** Hull overlap, or a landing zone (new or existing) that something would block. */
  private collides(boxes: Obb[], land: Obb[], ignore: string): boolean {
    for (const [id, e] of this.placed) {
      // the parent touches face to face, so only hull-vs-hull is skipped for it
      if ((id !== ignore && anyOverlap(boxes, e.boxes)) || anyOverlap(boxes, e.land) || anyOverlap(land, e.boxes)) return true;
    }
    return false;
  }

  /** Pick a weighted part/socket that fits on `open`; returns the new node id or null. */
  tryPlace(open: OpenSocket, rng: () => number, target: number, only?: string[]): string | null {
    const { cat, settings } = this;
    const parent = this.placed.get(open.nodeId)!;
    const progress = this.nodes.length / target;
    const cands: { pid: string; sock: string; world: Matrix4; w: number; roll: number }[] = [];
    for (const [pid, part] of Object.entries(cat.parts)) {
      const g = part.gen;
      if (only ? !only.includes(pid) : !g.weight || this.theme?.weights[pid] === 0) continue;
      if (g.tiers && !g.tiers.includes(settings.tier)) continue;
      if (g.maxCount !== undefined && (this.counts[pid] ?? 0) >= g.maxCount) continue;
      const socks = attachSockets(part);
      for (const cs of socks) {
        const c = compat(cat, open.socket.type, cs.type);
        if (c === 'no' || (c === 'adapter' && !settings.allowAdapters)) continue;
        // parts with a landing zone try all four rolls so the deck can face away from the station
        for (const roll of part.landing ? [0, 90, 180, 270] : [0]) {
        const world = childWorld(parent.world, open.socket, cs, roll);
        if (this.collides(obbs(part, world), landingObbs(part, world), open.nodeId)) continue;
        let w = ((g.weight || 1) / socks.length) * (this.theme?.weights[pid] ?? 1);
        const branchy = part.category === 'core' || part.category === 'connector';
        if (branchy) w *= progress < 0.6 ? 1 : 0.25;
        else if (progress < 0.3) w *= 0.5;
        if (part.category === 'dock' && !this.hasCategory('dock') && progress > 0.4) w *= 4;
        cands.push({ pid, sock: cs.name, world, w, roll });
        }
      }
    }
    if (!cands.length) return null;
    let r = rng() * cands.reduce((s, c) => s + c.w, 0);
    let pick = cands[cands.length - 1];
    for (const c of cands) { r -= c.w; if (r <= 0) { pick = c; break; } }
    const id = nextId({ nodes: this.nodes } as Layout);
    this.add({ id, part: pick.pid, parent: open.nodeId, parentSocket: open.socket.name, socket: pick.sock, roll: pick.roll },
      pick.world, parent.depth + 1);
    return id;
  }

  grow(rng: () => number, queue: OpenSocket[], target: number): void {
    while (queue.length && this.nodes.length < target) {
      const [q] = queue.splice(Math.floor(rng() * queue.length), 1);
      const depth = this.placed.get(q.nodeId)!.depth;
      if (depth >= MAX_DEPTH || rng() < 0.05 + 0.08 * depth) continue;
      const id = this.tryPlace(q, rng, target);
      if (id) {
        const e = this.placed.get(id)!;
        for (const s of e.part.sockets) if (s.name !== e.node.socket) queue.push({ nodeId: id, socket: s });
      }
    }
  }

  toLayout(name: string, seed: number): Layout {
    return { version: 1, name, seed, settings: this.settings, nodes: this.nodes };
  }
}

function pickWeighted<T>(items: [T, number][], rng: () => number): T {
  let r = rng() * items.reduce((s, i) => s + i[1], 0);
  for (const [v, w] of items) { r -= w; if (r <= 0) return v; }
  return items[items.length - 1][0];
}

/** Spine hub, four spokes (truss, junction, silo) and four quarter arcs closing a 240 m ring. */
export function ringWheel(): LayoutNode[] {
  const out: LayoutNode[] = [{ id: 'n0', part: 'PART_CORE_SPINE' }];
  const add = (part: string, parent: string, parentSocket: string, socket: string): string => {
    const id = `n${out.length}`;
    out.push({ id, part, parent, parentSocket, socket, roll: 0 });
    return id;
  };
  const silos = ['Mid_E', 'Mid_N', 'Mid_W', 'Mid_S'].map((mid) => {
    const truss = add('PART_ARM_TRUSS', 'n0', mid, 'Root');
    const junction = add('PART_ARM_JUNCTION_T', truss, 'Tip', 'NegZ');
    return add('PART_UTIL_FUEL_SILO', junction, 'PosZ', 'Mount');
  });
  let arc = add('PART_CORE_RING_SEG', silos[0], 'EndCap', 'InnerSpoke');
  for (let i = 1; i < 4; i++) arc = add('PART_CORE_RING_SEG', arc, 'ArcEnd', 'ArcStart');
  return out;
}

/** Same (catalog, seed, settings) always gives the same layout. */
export function generate(cat: Catalog, seed: number, settings: GenSettings): Layout {
  const [lo, hi] = TIER_RANGE[settings.tier];
  const roots = Object.entries(cat.parts).filter(([, p]) => (p.gen.rootWeight ?? 0) > 0)
    .map(([id, p]) => [id, p.gen.rootWeight!] as [string, number]);
  let best: Builder | null = null;
  for (let attempt = 0; attempt < ATTEMPTS; attempt++) {
    const rng = mulberry32(mix(seed, attempt));
    const b = new Builder(cat, settings);
    // own stream, so non-wheel seeds give the same station as before rings existed
    const wheel = settings.tier !== 'S' && mulberry32(mix(seed, attempt + 9999))() < (b.theme?.ring ?? 0);
    const rootId = wheel ? 'PART_CORE_SPINE' : pickWeighted(roots, rng);
    if (wheel) for (const n of ringWheel()) b.addNode(n);
    else b.add({ id: 'n0', part: rootId }, new Matrix4(), 0);
    // a wheel is already 17 parts, so it needs room to grow beyond that
    const target = Math.max(wheel ? 20 : 0, lo + Math.floor(rng() * (hi - lo + 1)));
    const start = openSockets(b.toLayout('', seed), b.placed);
    // wheel parts sit at depth 0 so growth from them is not cut off by the depth limit
    b.grow(rng, start, target);
    if (!b.hasCategory('dock')) {  // every station needs somewhere to land
      const docks = Object.entries(cat.parts).filter(([, p]) => p.category === 'dock' && p.gen.weight).map(([id]) => id);
      for (const o of openSockets(b.toLayout('', seed), b.placed)) {
        if (b.tryPlace(o, rng, target, docks)) break;
      }
    }
    if (b.hasCategory('dock') && (!best || b.nodes.length > best.nodes.length)) best = b;
    if (b.hasCategory('dock') && b.nodes.length >= lo) break;
  }
  const b = best ?? new Builder(cat, settings);
  return b.toLayout(`Station ${seed}`, seed);
}

/** Drop everything below `id` and grow it again. The rest of the layout stays fixed. */
export function rerollSubtree(cat: Catalog, layout: Layout, id: string, salt: number): Layout {
  const base = removeSubtree(layout, id);
  const keep = clone1(layout, id);
  base.nodes.push(keep);
  const b = Builder.from(cat, base);
  const rng = mulberry32(mix(layout.seed, salt * 7919 + 1));
  const [, hi] = TIER_RANGE[layout.settings.tier];
  const e = b.placed.get(id);
  if (!e) return layout;
  const queue = e.part.sockets.filter((s) => s.name !== e.node.socket || !e.node.parent)
    .map((socket) => ({ nodeId: id, socket }));
  const target = Math.max(b.nodes.length + 2, Math.min(hi, b.nodes.length + 3 + Math.floor(rng() * 6)));
  const required = queue.filter((open) => e.part.requiredSockets?.includes(open.socket.name));
  for (const open of required) {
    if (!b.tryPlace(open, rng, target)) return layout;
  }
  const remaining = required.length ? openSockets(b.toLayout(layout.name, layout.seed), b.placed)
    .filter((open) => open.nodeId === id || b.placed.get(open.nodeId)?.node.parent === id) : queue;
  b.grow(rng, remaining, target);
  return b.toLayout(layout.name, layout.seed);
}

function clone1(layout: Layout, id: string): LayoutNode {
  const n = layout.nodes.find((x) => x.id === id)!;
  return { ...n };
}

export { descendants };

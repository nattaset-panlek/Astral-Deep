import { Matrix4, Vector3 } from 'three';
import { compat, findSocket } from './catalog';
import { anyOverlap, landingObbs, obbs } from './collide';
import { childWorld } from './snap';
import type { Catalog, Layout, LayoutNode, PartDef, SocketDef } from './types';

export interface Placed { node: LayoutNode; part: PartDef; world: Matrix4; depth: number }
export interface Resolved { placed: Map<string, Placed>; warnings: string[] }

/** Recompute every world transform from the graph. Layout files never store transforms. */
export function resolve(cat: Catalog, layout: Layout): Resolved {
  const placed = new Map<string, Placed>();
  const warnings: string[] = [];
  const used = new Set<string>();
  const mated = new Set<string>();
  for (const node of layout.nodes) {
    const part = cat.parts[node.part];
    if (!part) { warnings.push(`${node.id}: unknown part ${node.part}`); continue; }
    if (!node.parent) {
      placed.set(node.id, { node, part, world: new Matrix4(), depth: 0 });
      continue;
    }
    const parent = placed.get(node.parent);
    if (!parent) { warnings.push(`${node.id}: parent ${node.parent} missing`); continue; }
    const ps = findSocket(parent.part, node.parentSocket ?? '');
    const cs = findSocket(part, node.socket ?? '');
    if (!ps || !cs) { warnings.push(`${node.id}: unknown socket ${node.parentSocket} / ${node.socket}`); continue; }
    const key = `${node.parent}:${ps.name}`;
    if (used.has(key)) warnings.push(`${node.id}: socket ${key} already used`);
    used.add(key);
    const c = compat(cat, ps.type, cs.type);
    if (c === 'no') warnings.push(`${node.id}: ${ps.type} cannot mate ${cs.type}`);
    else {
      mated.add(key);
      mated.add(`${node.id}:${cs.name}`);
      if (c === 'adapter') warnings.push(`${node.id}: size mismatch joint ${ps.type} -> ${cs.type}`);
    }
    placed.set(node.id, { node, part, world: childWorld(parent.world, ps, cs, node.roll ?? 0), depth: parent.depth + 1 });
  }
  for (const [id, p] of placed) {
    for (const socket of p.part.requiredSockets ?? []) {
      if (!mated.has(`${id}:${socket}`)) warnings.push(`${id}: required socket ${socket} is open`);
    }
    const land = landingObbs(p.part, p.world);
    if (!land.length) continue;
    for (const [oid, o] of placed) {
      if (oid !== id && anyOverlap(land, obbs(o.part, o.world))) warnings.push(`${id}: landing zone blocked by ${oid} (${o.node.part})`);
    }
  }
  return { placed, warnings };
}

export interface OpenSocket { nodeId: string; socket: SocketDef }

/** Every pair of sockets that meets face to face: tree joints, plus the ones that close a ring on itself. */
export function joints(placed: Map<string, Placed>): { sockets: Set<string>; pairs: Set<string> } {
  const all = [...placed].flatMap(([id, p]) => p.part.sockets.map((s) => ({
    id, name: s.name,
    pos: new Vector3(...s.pos).applyMatrix4(p.world),
    n: new Vector3(...s.normal).transformDirection(p.world),
  })));
  const sockets = new Set<string>(), pairs = new Set<string>();
  for (const a of all) for (const b of all) {
    if (a.id !== b.id && a.pos.distanceTo(b.pos) < 0.1 && a.n.dot(b.n) < -0.99) {
      sockets.add(`${a.id}:${a.name}`);
      pairs.add(`${a.id}|${b.id}`);
    }
  }
  return { sockets, pairs };
}

/** Hull overlaps between parts that are not joined to each other. */
export function overlaps(placed: Map<string, Placed>): string[] {
  const { pairs } = joints(placed);
  const list = [...placed].map(([id, p]) => ({ id, parent: p.node.parent, boxes: obbs(p.part, p.world) }));
  const out: string[] = [];
  for (let i = 0; i < list.length; i++) for (let j = i + 1; j < list.length; j++) {
    const a = list[i], b = list[j];
    if (a.parent === b.id || b.parent === a.id || pairs.has(`${a.id}|${b.id}`)) continue;
    if (anyOverlap(a.boxes, b.boxes)) out.push(`overlap: ${a.id} / ${b.id}`);
  }
  return out;
}

export function openSockets(layout: Layout, placed: Map<string, Placed>): OpenSocket[] {
  const taken = new Set(layout.nodes.filter((n) => n.parent).map((n) => `${n.parent}:${n.parentSocket}`));
  for (const k of joints(placed).sockets) taken.add(k);
  const out: OpenSocket[] = [];
  for (const [id, p] of placed) {
    for (const s of p.part.sockets) {
      if (s.name === p.node.socket && p.node.parent) continue;
      if (!taken.has(`${id}:${s.name}`)) out.push({ nodeId: id, socket: s });
    }
  }
  return out;
}

export function descendants(layout: Layout, id: string): Set<string> {
  const out = new Set<string>([id]);
  let grew = true;
  while (grew) {
    grew = false;
    for (const n of layout.nodes) {
      if (n.parent && out.has(n.parent) && !out.has(n.id)) { out.add(n.id); grew = true; }
    }
  }
  return out;
}

export function nextId(layout: Layout): string {
  let m = -1;
  for (const n of layout.nodes) { const k = /^n(\d+)$/.exec(n.id); if (k) m = Math.max(m, +k[1]); }
  return `n${m + 1}`;
}

export function clone(layout: Layout): Layout { return structuredClone(layout); }

export function removeSubtree(layout: Layout, id: string): Layout {
  const gone = descendants(layout, id);
  const out = clone(layout);
  out.nodes = out.nodes.filter((n) => !gone.has(n.id));
  return out;
}

export function attach(layout: Layout, parentId: string, parentSocket: string, part: string, socket: string, roll = 0): Layout {
  const out = clone(layout);
  out.nodes.push({ id: nextId(out), part, parent: parentId, parentSocket, socket, roll });
  return out;
}

/** Swap a node's part. Keeps its joint when the new part has a compatible socket, drops children whose socket vanished. */
export function replacePart(cat: Catalog, layout: Layout, id: string, partId: string): { layout: Layout; dropped: number } {
  const out = clone(layout);
  const node = out.nodes.find((n) => n.id === id);
  const part = cat.parts[partId];
  if (!node || !part) return { layout, dropped: 0 };
  const parent = node.parent ? out.nodes.find((n) => n.id === node.parent) : undefined;
  const pPart = parent ? cat.parts[parent.part] : undefined;
  const ps = pPart && node.parentSocket ? findSocket(pPart, node.parentSocket) : undefined;
  if (ps) {
    const keep = node.socket ? findSocket(part, node.socket) : undefined;
    const pick = keep && compat(cat, ps.type, keep.type) !== 'no'
      ? keep
      : part.sockets.find((s) => compat(cat, ps.type, s.type) !== 'no');
    if (!pick) return { layout, dropped: 0 };
    node.socket = pick.name;
  }
  node.part = partId;
  let dropped = 0;
  for (const c of out.nodes.filter((n) => n.parent === id)) {
    if (!findSocket(part, c.parentSocket ?? '')) {
      dropped += descendants(out, c.id).size;
      out.nodes = out.nodes.filter((n) => !descendants(out, c.id).has(n.id));
    }
  }
  return { layout: out, dropped };
}

/**
 * Validate an imported file. Throws with a readable reason instead of loading a broken station.
 * A file with a seed and no nodes is a "seed spec": the caller generates it.
 */
export function parseLayout(cat: Catalog, text: string): Layout {
  const l = JSON.parse(text) as Partial<Layout> | null;
  if (!l || l.version !== 1) throw new Error('not a station file (version must be 1)');
  const nodes = l.nodes ?? [];
  if (!Array.isArray(nodes)) throw new Error('nodes must be a list');
  if (!nodes.length && !Number.isInteger(l.seed)) throw new Error('needs either nodes or a seed');
  const s = l.settings;
  const settings = {
    tier: s?.tier === 'S' || s?.tier === 'L' ? s.tier : 'M' as const,
    allowAdapters: !!s?.allowAdapters,
    ...(typeof s?.theme === 'string' && cat.themes?.[s.theme] ? { theme: s.theme } : {}),
  };
  const ids = new Set<string>();
  for (const [i, n] of nodes.entries()) {
    if (!n || typeof n.id !== 'string' || !/^[\w-]+$/.test(n.id) || ids.has(n.id)) throw new Error(`node ${i}: bad or duplicate id`);
    if (!Object.hasOwn(cat.parts, n.part)) throw new Error(`${n.id}: unknown part`);
    if (!n.parent !== (i === 0)) throw new Error(`${n.id}: only the first node may have no parent`);
    if (n.roll !== undefined && !Number.isFinite(n.roll)) throw new Error(`${n.id}: roll must be a number`);
    ids.add(n.id);
  }
  const out: Layout = {
    version: 1,
    name: typeof l.name === 'string' ? l.name : 'Imported station',
    ...(typeof l.description === 'string' ? { description: l.description } : {}),
    seed: Number.isInteger(l.seed) ? l.seed! : 0,
    settings,
    nodes,
  };
  const { placed } = resolve(cat, out);
  const lost = nodes.find((n) => !placed.has(n.id));
  if (lost) throw new Error(`${lost.id}: cannot be placed (missing parent or unknown socket)`);
  return out;
}

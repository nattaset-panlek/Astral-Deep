import type { Catalog, PartDef, SocketDef } from './types';

export type Compat = 'ok' | 'adapter' | 'no';

/** ok = same family joint, adapter = size mismatch that still physically mates (warned), no = never. */
export function compat(cat: Catalog, a: string, b: string): Compat {
  const t = cat.socketTypes[a];
  if (!t) return 'no';
  if (t.mates.includes(b)) return 'ok';
  if (t.adapters.includes(b)) return 'adapter';
  return 'no';
}

export function findSocket(part: PartDef, name: string): SocketDef | undefined {
  return part.sockets.find((s) => s.name === name);
}

/** Sockets a part may be attached by (catalog gen.attach, else all). */
export function attachSockets(part: PartDef): SocketDef[] {
  const list = part.gen.attach;
  return list ? part.sockets.filter((s) => list.includes(s.name)) : part.sockets;
}

export function validateCatalog(cat: Catalog): string[] {
  const w: string[] = [];
  for (const [id, p] of Object.entries(cat.parts)) {
    for (const s of [...p.sockets, ...p.anchors]) {
      const len = Math.hypot(...s.normal);
      if (Math.abs(len - 1) > 0.01) w.push(`${id}.${s.name}: normal length ${len.toFixed(3)}`);
    }
    for (const s of p.sockets) if (!cat.socketTypes[s.type]) w.push(`${id}.${s.name}: unknown type ${s.type}`);
    for (const a of p.gen.attach ?? []) if (!findSocket(p, a)) w.push(`${id}: gen.attach has unknown socket ${a}`);
    for (const s of p.requiredSockets ?? []) if (!findSocket(p, s)) w.push(`${id}: requiredSockets has unknown socket ${s}`);
  }
  return w;
}

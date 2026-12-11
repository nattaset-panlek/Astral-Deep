// All data is in Unity coordinates (+X right, +Y up, +Z forward), metres.
export type V3 = [number, number, number];
export type Tier = 'S' | 'M' | 'L';

export interface SocketDef { name: string; type: string; pos: V3; normal: V3 }
export interface BoxDef { center: V3; size: V3; yaw?: number }
export interface PartGen { weight: number; rootWeight?: number; maxCount?: number; tiers?: Tier[]; attach?: string[] }
export interface PartDef {
  mesh: string;
  size: V3;
  center: V3;
  category: 'core' | 'connector' | 'dock' | 'utility';
  note?: string;
  gen: PartGen;
  sockets: SocketDef[];
  /** Sockets that must be mated in a complete layout. */
  requiredSockets?: string[];
  anchors: SocketDef[];
  collide?: BoxDef[];
  /** Keep-out volumes (ship approach / touchdown). Nothing else may intrude into them. */
  landing?: BoxDef[];
}
export interface SocketTypeDef { mates: string[]; adapters: string[] }
export interface Catalog { version: number; unit: string; socketTypes: Record<string, SocketTypeDef>; parts: Record<string, PartDef>; themes?: Record<string, ThemeDef> }

/** Seeded-random flavour: weight multipliers per part, and the chance (tier M/L) to start from a full ring wheel. */
export interface ThemeDef { ring: number; weights: Record<string, number> }
export interface GenSettings { tier: Tier; allowAdapters: boolean; theme?: string }
export interface LayoutNode { id: string; part: string; parent?: string; parentSocket?: string; socket?: string; roll?: number }
export interface Layout { version: 1; name: string; description?: string; seed: number; settings: GenSettings; nodes: LayoutNode[] }

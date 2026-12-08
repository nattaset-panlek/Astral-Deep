import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Catalog, Layout } from '../src/core/types';

export const ROOT = join(__dirname, '..');
export const PARTS_DIR = join(ROOT, '..', '..', 'Assets', 'Addressable', 'Stations');
export const catalog = JSON.parse(readFileSync(join(ROOT, 'data', 'catalog.json'), 'utf8')) as Catalog;
export const sample = (f: string) => JSON.parse(readFileSync(join(ROOT, 'data', 'layouts', f), 'utf8')) as Layout;

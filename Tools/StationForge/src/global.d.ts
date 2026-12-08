interface ForgeInit {
  args: { open: string | null; seed: string | null; variants: boolean; screenshot: string | null };
  partsFolder: string;
  catalog: string;
  layoutsDir: string;
  presetsDir: string;
}
interface LibraryFile { file: string; text: string }
interface Forge {
  init(): Promise<ForgeInit>;
  readMesh(folder: string, mesh: string): Promise<Uint8Array | null>;
  readText(file: string): Promise<string>;
  writeText(file: string, text: string): Promise<boolean>;
  openDialog(dir: string): Promise<string | null>;
  saveDialog(dir: string, name: string): Promise<string | null>;
  chooseFolder(): Promise<string | null>;
  library(): Promise<{ presets: LibraryFile[]; custom: LibraryFile[] }>;
  addToLibrary(name: string, text: string): Promise<string>;
  ready(): void;
}
interface Window { forge: Forge }

const plaintextLanguageId = "plaintext";

const languageByBaseName: Readonly<Record<string, string>> = {
  dockerfile: "dockerfile",
};

const languageByExtension: Readonly<Record<string, string>> = {
  cs: "csharp",
  ts: "typescript",
  tsx: "typescript",
  mts: "typescript",
  cts: "typescript",
  js: "javascript",
  jsx: "javascript",
  mjs: "javascript",
  cjs: "javascript",
  py: "python",
  go: "go",
  rs: "rust",
  json: "json",
  jsonc: "json",
  css: "css",
  scss: "scss",
  less: "less",
  html: "html",
  htm: "html",
  xml: "xml",
  csproj: "xml",
  props: "xml",
  targets: "xml",
  xaml: "xml",
  svg: "xml",
  yml: "yaml",
  yaml: "yaml",
  md: "markdown",
  mdx: "markdown",
  sh: "shell",
  bash: "shell",
  bats: "shell",
  zsh: "shell",
  ps1: "powershell",
  psm1: "powershell",
  psd1: "powershell",
  sql: "sql",
  toml: "ini",
  ini: "ini",
  cfg: "ini",
  java: "java",
  kt: "kotlin",
  kts: "kotlin",
  c: "c",
  h: "cpp",
  cc: "cpp",
  cxx: "cpp",
  cpp: "cpp",
  hh: "cpp",
  hpp: "cpp",
  hxx: "cpp",
  rb: "ruby",
  php: "php",
  scala: "scala",
  sc: "scala",
  fs: "fsharp",
  fsi: "fsharp",
  fsx: "fsharp",
  swift: "swift",
  dart: "dart",
  cshtml: "razor",
  razor: "razor",
  graphql: "graphql",
  gql: "graphql",
  proto: "protobuf",
  tf: "hcl",
  hcl: "hcl",
  bicep: "bicep",
  bat: "bat",
  cmd: "bat",
};

/** Maps a repository path to a Monaco language id registered by `monacoRuntime`, falling back to `plaintext`. */
export function detectMonacoLanguage(path: string): string {
  const segments = path.split("/");
  const fileName = segments.at(-1) ?? path;
  if (fileName === "") {
    return plaintextLanguageId;
  }
  const baseName = fileName.toLowerCase();
  const baseNameLanguage = languageByBaseName[baseName];
  if (baseNameLanguage !== undefined) {
    return baseNameLanguage;
  }
  const dotIndex = fileName.lastIndexOf(".");
  if (dotIndex > 0) {
    const extension = fileName.slice(dotIndex + 1).toLowerCase();
    const extensionLanguage = languageByExtension[extension];
    if (extensionLanguage !== undefined) {
      return extensionLanguage;
    }
  }
  return plaintextLanguageId;
}

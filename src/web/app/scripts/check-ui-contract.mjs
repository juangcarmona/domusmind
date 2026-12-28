import { readdir, readFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import postcss from "postcss";

const source = new URL("../src/", import.meta.url);
const surfaces = ["features/chats/", "features/homes/", "features/settings/homes/", "features/agents/"];
const radiusProperty = /^border(?:-[a-z]+){0,3}-radius$/;
const sharedRadius = /^(?:0|var\(--radius-(?:sm|md|lg)\))(?:\s+(?:0|var\(--radius-(?:sm|md|lg)\))){0,3}$/;
const violations = [];

async function checkFolder(folder) {
  const entries = await readdir(folder, { withFileTypes: true });
  for (const entry of entries) {
    const path = new URL(entry.name + (entry.isDirectory() ? "/" : ""), folder);
    if (entry.isDirectory()) await checkFolder(path);
    else if (entry.name.endsWith(".css")) {
      const css = postcss.parse(await readFile(path, "utf8"), { from: fileURLToPath(path) });
      css.walkDecls(declaration => {
        const property = declaration.prop.toLowerCase();
        if (property.startsWith("--radius-") || property.startsWith("--lh-radius-") ||
            (radiusProperty.test(property) && !sharedRadius.test(declaration.value.trim()))) {
          violations.push(`${fileURLToPath(path)}:${declaration.source.start.line}: ${declaration.toString()}`);
        }
      });
    }
  }
}

for (const surface of surfaces) {
  try {
    await checkFolder(new URL(surface, source));
  } catch (error) {
    // Casas remains under settings until its own surface is introduced.
    if (surface !== "features/homes/" || error.code !== "ENOENT") throw error;
  }
}

if (violations.length) {
  console.error("Use square corners or DomusMind's shared radius tokens. Define radius tokens in the theme only.");
  console.error(violations.join("\n"));
  process.exitCode = 1;
}

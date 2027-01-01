import { readFileSync, readdirSync } from 'node:fs';
import ts from 'typescript';

// A review aid: brands, technical examples and excluded screens need human judgment.
function scan(directory) {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const path = `${directory}/${entry.name}`;
    if (entry.isDirectory()) { scan(path); continue; }
    if (!path.endsWith('.tsx') || path.includes('.test.')) continue;
    const source = ts.createSourceFile(path, readFileSync(path, 'utf8'), ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX);
    function visit(node) {
      let text;
      if (ts.isJsxText(node)) text = node.text.trim();
      if (ts.isJsxAttribute(node) && ['aria-label', 'alt', 'title', 'placeholder'].includes(node.name.getText(source)) && node.initializer && ts.isStringLiteral(node.initializer)) text = node.initializer.text;
      if (text && /\p{L}/u.test(text)) {
        const line = source.getLineAndCharacterOfPosition(node.getStart(source)).line + 1;
        console.log(`${path}:${line}: ${text}`);
      }
      ts.forEachChild(node, visit);
    }
    visit(source);
  }
}
scan('src');

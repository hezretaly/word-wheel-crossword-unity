// Renders the world backdrops drawn in Assets/Scenes/world-wheel-drafts.html (the SCENES
// table, coloured from each world's palette in T) to placeholder images for the game:
// Assets/Art/Worlds/Placeholders/<key>.jpg, 1440 x 3120 (the backdrop art size).
// A real image at Assets/Art/Worlds/<key>.jpg or .png replaces the placeholder in the builder.
//
// Usage (macOS, from the project root):  node Tools/Art/placeholder_backdrops.js
// Needs only Node and the system's qlmanage (SVG -> PNG) and sips (PNG -> JPG).

const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const root = path.resolve(__dirname, '..', '..');
const drafts = fs.readFileSync(path.join(root, 'Assets/Scenes/world-wheel-drafts.html'), 'utf8');
const outDir = path.join(root, 'Assets/Art/Worlds/Placeholders');
const tmpDir = fs.mkdtempSync(path.join(require('os').tmpdir(), 'backdrops-'));

// Pull the palette table, the star positions and the scene functions out of the drafts' script.
const script = drafts.slice(drafts.indexOf('<script>') + 8, drafts.lastIndexOf('</script>'));
const between = (start, end) => {
  const a = script.indexOf(start);
  const b = script.indexOf(end, a);
  if (a < 0 || b < 0) throw new Error(`Can't find ${start} in the drafts`);
  return script.slice(a, b);
};
const code = [
  between('const T=[', '];') + '];',
  between('const STARS=', '\n'),
  between('const svg=', 'const dimLayer'),
  'module.exports={T,SCENES};',
].join('\n');
const sandbox = { module: { exports: {} } };
new Function('module', code)(sandbox.module);
const { T, SCENES } = sandbox.module.exports;

// The scenes are drawn on a 240 x 427 (9:16) phone. The art is 1440 x 3120 (9:19.5), so the
// canvas is 240 x 520 with the scene at the bottom and extra sky above it.
const W = 240, H = 520, SCENE_H = 427, SCALE = 6;
fs.mkdirSync(outDir, { recursive: true });
for (const t of T) {
  const key = t.name.toLowerCase();
  const inner = SCENES[t.name](t).replace(/^<svg[^>]*>/, '').replace(/<\/svg>$/, '');
  // qlmanage only renders square images faithfully, so draw the canvas centred on a square
  // (scaled with a transform; it ignores viewBox) and crop the middle out afterwards.
  const side = H * SCALE;
  const svgText = `<svg xmlns="http://www.w3.org/2000/svg" width="${side}" height="${side}">` +
    `<g transform="translate(${(side - W * SCALE) / 2},0) scale(${SCALE})"><rect width="${W}" height="${H}" fill="${t.bg}"/>` +
    `<g transform="translate(0,${H - SCENE_H})">${inner}</g></g></svg>`;
  const svgPath = path.join(tmpDir, `${key}.svg`);
  fs.writeFileSync(svgPath, svgText);
  execFileSync('qlmanage', ['-t', '-s', String(H * SCALE), '-o', tmpDir, svgPath], { stdio: 'ignore' });
  const jpg = path.join(outDir, `${key}.jpg`);
  execFileSync('sips', ['-c', String(H * SCALE), String(W * SCALE), '-s', 'format', 'jpeg', '-s', 'formatOptions', '85',
    `${svgPath}.png`, '--out', jpg], { stdio: 'ignore' });
  console.log(`${path.relative(root, jpg)}  (${t.name})`);
}
fs.rmSync(tmpDir, { recursive: true, force: true });

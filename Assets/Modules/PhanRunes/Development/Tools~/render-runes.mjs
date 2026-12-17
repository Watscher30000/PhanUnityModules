import { createHash } from 'node:crypto';
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Resvg } from '@resvg/resvg-js';

const here = dirname(fileURLToPath(import.meta.url));
const glyphDir = join(here, 'glyphs');
const textureDir = join(here, '..', '..', 'DotUnity', 'Textures');

const PX_PER_GRID = 6.4;
const CELL = 20;
const BOX_X = 5;
const COLUMNS = 13;
const SHEET_W = 2048;
const SHEET_H = 1024;
const STROKE = 1.25;
const DOT_R = 1;

const LOWER = [...'abcdefghijklmnopqrstuvwxyz'];
const UPPER = LOWER.map(c => c.toUpperCase());
const DIGITS = [...'0123456789'];
const PUNCTUATION = ['.', ':', ',', '=', '+', '-', '*', '(', ')', '?'];
const ROWS = [LOWER.slice(0, 13), LOWER.slice(13), UPPER.slice(0, 13), UPPER.slice(13), DIGITS, PUNCTUATION];

const ATTRS = `fill="none" stroke="#fff" stroke-width="${STROKE}" stroke-linecap="round" stroke-linejoin="round"`;

function shapes(glyph) {
  return glyph.split('|').map(part => {
    if (part.startsWith('.')) {
      const [x, y] = part.slice(1).split(',');
      return `<circle cx="${x}" cy="${y}" r="${DOT_R}" fill="#fff" stroke="none"/>`;
    }
    return `<path d="${part}"/>`;
  }).join('');
}

function svg(width, height, viewBox, body) {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="${viewBox}"><g ${ATTRS}>${body}</g></svg>`;
}

function render(markup, background) {
  return new Resvg(markup, { background, font: { loadSystemFonts: false } }).render();
}

function lookup(set, ch) {
  if (DIGITS.includes(ch)) return set.digits[ch];
  if (PUNCTUATION.includes(ch)) return set.punctuation[ch];
  if (LOWER.includes(ch)) return set.lower?.[ch] ?? set.upper?.[ch.toUpperCase()];
  return set.upper?.[ch] ?? set.lower?.[ch.toLowerCase()];
}

function checkKeys(errors, file, label, table, expected) {
  if (!table) {
    errors.push(`${file}: missing "${label}"`);
    return;
  }
  const keys = Object.keys(table);
  for (const k of expected) if (!keys.includes(k)) errors.push(`${file}: ${label} is missing "${k}"`);
  for (const k of keys) if (!expected.includes(k)) errors.push(`${file}: ${label} has unexpected "${k}"`);
  for (const [k, v] of Object.entries(table)) {
    if (typeof v !== 'string' || v.trim() === '') errors.push(`${file}: ${label} "${k}" is empty`);
  }
}

function checkInsideCell(errors, file, key, glyph) {
  const size = CELL * 3 * PX_PER_GRID;
  const image = render(svg(size, size, `${-BOX_X - CELL} ${-CELL} ${CELL * 3} ${CELL * 3}`, shapes(glyph)));
  const lo = CELL * PX_PER_GRID;
  const hi = lo * 2;
  const px = image.pixels;
  for (let y = 0; y < image.height; y++) {
    for (let x = 0; x < image.width; x++) {
      const inside = x >= lo && x < hi && y >= lo && y < hi;
      if (!inside && px[(y * image.width + x) * 4 + 3] > 0) {
        errors.push(`${file}: "${key}" draws outside its cell`);
        return null;
      }
    }
  }
  return createHash('sha1').update(px).digest('hex');
}

function validate(file, set) {
  const errors = [];
  const cases = { both: ['lower', 'upper'], lower: ['lower'], upper: ['upper'] }[set.cases];
  if (!set.name) errors.push(`${file}: missing "name"`);
  if (!cases) errors.push(`${file}: "cases" must be both, lower or upper`);
  if (cases?.includes('lower')) checkKeys(errors, file, 'lower', set.lower, LOWER);
  if (cases?.includes('upper')) checkKeys(errors, file, 'upper', set.upper, UPPER);
  checkKeys(errors, file, 'digits', set.digits, DIGITS);
  checkKeys(errors, file, 'punctuation', set.punctuation, PUNCTUATION);
  if (errors.length) return errors;

  const seen = new Map();
  for (const label of [...cases, 'digits', 'punctuation']) {
    for (const [key, glyph] of Object.entries(set[label])) {
      const hash = checkInsideCell(errors, file, key, glyph);
      if (!hash) continue;
      if (seen.has(hash)) errors.push(`${file}: "${key}" looks the same as "${seen.get(hash)}"`);
      else seen.set(hash, key);
    }
  }
  return errors;
}

function sheet(set) {
  const body = ROWS.flatMap((row, r) => row.map((ch, c) =>
    `<g transform="translate(${c * CELL + BOX_X} ${r * CELL})">${shapes(lookup(set, ch))}</g>`)).join('');
  return svg(SHEET_W, SHEET_H, `0 0 ${SHEET_W / PX_PER_GRID} ${SHEET_H / PX_PER_GRID}`, body);
}

const previewIndex = process.argv.indexOf('--preview');
const previewDir = previewIndex > 0 ? process.argv[previewIndex + 1] : null;

const sets = readdirSync(glyphDir).filter(f => f.endsWith('.json')).sort()
  .map(file => ({ file, set: JSON.parse(readFileSync(join(glyphDir, file), 'utf8')) }));

const errors = sets.flatMap(({ file, set }) => validate(file, set));
if (errors.length) {
  for (const e of errors) console.error(e);
  console.error(`${errors.length} problem(s), nothing written.`);
  process.exit(1);
}

mkdirSync(textureDir, { recursive: true });
if (previewDir) mkdirSync(previewDir, { recursive: true });
for (const { set } of sets) {
  const markup = sheet(set);
  const name = `PhanRunes-${set.name}.png`;
  writeFileSync(join(textureDir, name), render(markup).asPng());
  if (previewDir) writeFileSync(join(previewDir, `PhanRunes-${set.name}-preview.png`), render(markup, '#20222a').asPng());
  console.log(`${name} (${set.cases})`);
}

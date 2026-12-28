import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import assert from 'node:assert/strict';
import test from 'node:test';

const script = readFileSync(new URL('../site/app.js', import.meta.url), 'utf8');
const apk = 'Jarvis-Android.apk';
const windows = 'Jarvis-Windows-x64.exe';

function release(tag, day, name, label) {
  return { tag_name: tag, published_at: '2026-07-0' + day + 'T12:00:00Z',
    assets: [{ name, state: 'uploaded', label, size: 1048576 }] };
}

async function render(releases) {
  const links = [windows, apk].map(asset => ({ dataset: { asset }, href: 'fallback' }));
  const children = [];
  const elements = {
    '#windows-version': {}, '#android-version': {}, '#android-updates': { hidden: true },
    '#android-history': { childNodes: children, replaceChildren() { children.length = 0; }, append(item) { children.push(item); } }
  };
  await runInNewContext(script, {
    AbortSignal,
    fetch: async url => ({ ok: !!releases && url.includes('/releases?'), json: async () => releases }),
    document: { querySelectorAll: () => links, querySelector: key => elements[key], createElement: () => ({}) }
  });
  return { links, children, desktop: elements['#windows-version'].textContent, version: elements['#android-version'].textContent };
}

test('cada plataforma usa a última publicação estável com arquivo completo', async () => {
  const { links, children, version } = await render([
    release('v2.5.3', 1, apk),
    release('desktop-3', 4, windows),
    { ...release('preview', 5, apk), prerelease: true },
    { ...release('rascunho', 6, apk), draft: true },
    release('v3', 3, apk, 'Android 2.5.4'),
    { ...release('incompleta', 7, apk), assets: [{ name: apk, state: 'starter', size: 0 }] }
  ]);
  assert.ok(links[0].href.endsWith('/desktop-3/' + windows));
  assert.ok(links[1].href.endsWith('/v3/' + apk));
  assert.equal(version, 'APK 2.5.4 · 1 MB');
  assert.ok(children[0].href.endsWith('/tag/v3'));
  assert.ok(children[2].href.endsWith('/tag/v2.5.3'));
});

test('sem API, mantém os links estáveis', async () => {
  const { links } = await render(null);
  assert.ok(links.every(link => link.href === 'fallback'));
});

test('a página identifica os dois pacotes da mesma versão', async () => {
  const { desktop, version } = await render([release('v2.6.1', 7, windows), release('v2.6.1', 7, apk, 'Android 2.6.1')]);
  assert.equal(desktop, 'EXE 2.6.1 · 1 MB');
  assert.equal(version, 'APK 2.6.1 · 1 MB');
});

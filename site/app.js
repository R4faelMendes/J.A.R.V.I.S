'use strict';
const repository = 'https://github.com/R4faelMendes/J.A.R.V.I.S';
async function loadHistory() {
  try {
    const response = await fetch('status.json', { signal: AbortSignal.timeout(8000) });
    if (!response.ok) return;
    const data = await response.json();
    if (!Array.isArray(data.commits) || data.commits.length === 0) return;
    const entries = data.commits.slice(0, 5).map(commit => {
      if (!/^[a-f0-9]{40}$/.test(commit.sha)) throw new Error('Commit inválido');
      const article = document.createElement('article');
      const time = document.createElement('time');
      const date = new Date(commit.date);
      time.dateTime = date.toISOString();
      time.textContent = date.toLocaleDateString('pt-BR', { timeZone: 'America/Sao_Paulo', day: '2-digit', month: 'short', year: 'numeric' });
      const link = document.createElement('a');
      link.href = `${repository}/commit/${commit.sha}`;
      link.textContent = commit.subject;
      article.append(time, link);
      return article;
    });
    document.querySelector('#timeline').replaceChildren(...entries);
  } catch { /* O histórico completo permanece acessível sem JavaScript ou rede. */ }
}
function packagesFor(releases, name) {
  return releases.flatMap(release => {
    if (release.draft || release.prerelease || !release.published_at || !release.tag_name) return [];
    const asset = release.assets?.find(item => item.name === name && item.state === 'uploaded' && item.size > 0);
    if (!asset) return [];
    const version = /^Android (\d+\.\d+\.\d+)$/.exec(asset.label)?.[1] ?? release.tag_name;
    const tag = encodeURIComponent(release.tag_name);
    return [{ version, tag, date: Date.parse(release.published_at), size: asset.size }];
  }).sort((a, b) => b.date - a.date);
}

async function loadRelease() {
  try {
    const response = await fetch('https://api.github.com/repos/R4faelMendes/J.A.R.V.I.S/releases?per_page=50', {
      signal: AbortSignal.timeout(8000), cache: 'no-store'
    });
    if (!response.ok) return;
    const releases = await response.json();
    if (!Array.isArray(releases)) return;
    for (const link of document.querySelectorAll('[data-asset]')) {
      const name = link.dataset.asset;
      const packages = packagesFor(releases, name);
      const current = packages[0];
      if (!current) {
        link.href = repository + '/releases';
        link.textContent = 'Consultar disponibilidade ↗';
        continue;
      }
      link.href = repository + '/releases/download/' + current.tag + '/' + encodeURIComponent(name);
      const size = (current.size / 1048576).toLocaleString('pt-BR', { maximumFractionDigits: 1 });
      if (name === 'Jarvis-Windows-x64.exe') {
        document.querySelector('#windows-version').textContent = 'EXE ' + current.version.replace(/^v(?=\d)/, '') + ' · ' + size + ' MB';
        continue;
      }
      document.querySelector('#android-version').textContent = 'APK ' + current.version + ' · ' + size + ' MB';
      const history = document.querySelector('#android-history');
      history.replaceChildren();
      for (const item of packages.slice(0, 3)) {
        const notes = document.createElement('a');
        notes.href = repository + '/releases/tag/' + item.tag;
        notes.textContent = item.version + ' (' + new Date(item.date).toLocaleDateString('pt-BR', { timeZone: 'America/Sao_Paulo' }) + ')';
        if (history.childNodes.length) history.append(' · ');
        history.append(notes);
      }
      document.querySelector('#android-updates').hidden = false;
    }
  } catch { /* Os links estáveis continuam disponíveis sem a API. */ }
}
loadHistory();
loadRelease();

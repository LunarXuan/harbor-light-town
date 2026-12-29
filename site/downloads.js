// Shared by the two EdgeOne handlers. No account credentials are sent to the browser.
export const assets = Object.freeze({
  'windows-3.1.2': { platform: 'windows', file: 'harbor-light-town-v3.1.2-preview-Windows-x64.zip' },
  'html-3.1.2': { platform: 'html', file: 'harbor-light-town-v3.1.2-preview.html' },
  'windows-3.1.1': { platform: 'windows', file: 'harbor-light-town-v3.1.1-preview-Windows-x64.zip' },
  'html-3.1.1': { platform: 'html', file: 'harbor-light-town-v3.1.1-preview.html' }
});

const allowedHosts = ['houshitown.com', 'www.houshitown.com'];
const empty = () => ({ windows: 0, html: 0 });
const noStore = { 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff' };

export function releaseCounts(releases) {
  const counts = empty();
  for (const release of releases) {
    if (release.draft) continue;
    for (const file of release.assets) {
      if (file.state !== 'uploaded' || !Number.isSafeInteger(file.download_count)) continue;
      if (/-Windows-x64\.zip$/i.test(file.name)) counts.windows += file.download_count;
      if (/\.html$/i.test(file.name)) counts.html += file.download_count;
    }
  }
  return counts;
}

// Give concurrent responses separate anonymous markers. No shared read-modify-write counter.
async function addMarker(storage, platform) {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  const id = Array.from(bytes, b => b.toString(16).padStart(2, '0')).join('');
  await storage().set('v1/' + platform + '/' + id, '1');
}

export async function download(context, storage) {
  const { request, params } = context;
  const key = params.file;
  if (!Object.prototype.hasOwnProperty.call(assets, key)) return new Response('Not found', { status: 404, headers: noStore });
  if (!['GET', 'HEAD'].includes(request.method)) return new Response(null, {status: 405, headers: { ...noStore, Allow: 'GET, HEAD' }});
  const { platform, file } = assets[key];
  // Never forward visitor headers or use an untrusted Host header for an upstream fetch.
  const url = 'https://houshitown.com/downloads/' + file;
  const direct = () => new Response(null, {status:302, headers:{ ...noStore, Location:url }});
  const headers = request.headers;
  if (headers.has('Range') || /prefetch|prerender/i.test([headers.get('purpose'), headers.get('sec-purpose')].join(' '))) return direct();
  const head = request.method === 'HEAD';
  const type = platform === 'windows' ? 'application/zip' : 'text/html';
  let bytes = null;
  try {
    const response = await fetch(url, {method:request.method, redirect:'manual'});
    if (response.status !== 200 || !(response.headers.get('content-type') || '').startsWith(type)) return direct();
    if (!head) {
      bytes = await response.arrayBuffer();
      if (bytes.byteLength === 0) return direct();
    }
  } catch { return direct(); }
  const result = new Response(bytes, {headers: {
    ...noStore, 'Content-Type': type, 'Content-Disposition': 'attachment; filename="' + file + '"'
  }});
  if (!head && allowedHosts.includes(new URL(request.url).hostname)) {
    const pending = addMarker(storage, platform).catch(() => {});
    if (typeof context.waitUntil === 'function') context.waitUntil(pending);
    else await pending;
  }
  return result;
}

async function webTotals(store) {
  const counts = empty();
  const { blobs } = await store.list({prefix:'v1/', consistency:'strong'});
  for (const {key} of blobs) {
    if (key.startsWith('v1/windows/')) counts.windows++;
    else if (key.startsWith('v1/html/')) counts.html++;
  }
  return counts;
}

async function githubTotals(store) {
  const key = 'cache/github';
  const prev = store && await store.get(key,{type:'json'}).catch(() => null);
  if (prev && Date.now() - prev.saved < 600000) return prev.counts;
  try {
    const totals = empty();
    for (let page = 1; ; page++) {
      const res = await fetch('https://api.github.com/repos/LunarXuan/harbor-light-town/releases?per_page=100&page=' + page,
        { headers: { 'User-Agent': 'Harbor-Light-Town', Accept: 'application/vnd.github+json' } });
      if (!res.ok) throw new Error('GitHub unavailable');
      const releases = await res.json();
      const part = releaseCounts(releases);
      totals.windows += part.windows;
      totals.html += part.html;
      if (releases.length < 100) break;
    }
    if (store) await store.setJSON(key,{saved:Date.now(),counts:totals}).catch(() => {});
    return totals;
  } catch { return prev?.counts || null; }
}

let recent;
export async function stats(storage) {
  if (!recent || recent.until <= Date.now()) {
    let store;
    try { store = storage(); } catch {}
    // A missing source must not be shown as zero, or prevent direct static downloads.
    const [web,github] = await Promise.all([webTotals(store).catch(() => null), githubTotals(store).catch(() => null)]);
    recent = { web, github, until: Date.now() + (web && github ? 60000 : 5000) };
  }
  const {web,github} = recent;
  return new Response(JSON.stringify({web,github}), { headers: {
    'Content-Type':'application/json; charset=utf-8',
    'X-Content-Type-Options':'nosniff',
    'Cache-Control':web && github ? 'public, max-age=60, s-maxage=60' : 'no-store'
  }});
}

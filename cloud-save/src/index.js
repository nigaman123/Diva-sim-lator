export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin") || "*";
    const headers = {
      "Access-Control-Allow-Origin": origin,
      "Access-Control-Allow-Methods": "GET, PUT, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type",
      "Vary": "Origin",
      "Content-Type": "application/json; charset=utf-8"
    };
    if (request.method === "OPTIONS") return new Response(null, { headers });
    const url = new URL(request.url);
    if (url.pathname !== "/save") return reply({ error: "not_found" }, 404, headers);
    const id = url.searchParams.get("id") || "";
    if (!/^[0-9a-f-]{36}$/i.test(id)) return reply({ error: "invalid_id" }, 400, headers);
    if (request.method === "GET") {
      const value = await env.DIVA_SAVE.get(id);
      return reply(value ? JSON.parse(value) : { found: false, money: 120, inventory: 0, fame: 0, storyChapter: 0, defeatedRivals: 0, revision: 0 }, 200, headers);
    }
    if (request.method === "PUT") {
      const length = Number(request.headers.get("Content-Length") || 0);
      if (length > 4096) return reply({ error: "payload_too_large" }, 413, headers);
      let data;
      try { data = await request.json(); } catch { return reply({ error: "invalid_json" }, 400, headers); }
      if (!data || typeof data !== "object" || Array.isArray(data)) return reply({ error: "invalid_payload" }, 400, headers);
      const money = Math.max(0, Math.min(999999999, Math.floor(Number(data.money))));
      const inventory = Math.max(0, Math.min(999999, Math.floor(Number(data.inventory))));
      const fame = Math.max(0, Math.min(99999999, Math.floor(Number(data.fame || 0))));
      const storyChapter = Math.max(0, Math.min(6, Math.floor(Number(data.storyChapter || 0))));
      const defeatedRivals = Math.max(0, Math.min(3, Math.floor(Number(data.defeatedRivals || 0))));
      if (!Number.isFinite(money) || !Number.isFinite(inventory) || !Number.isFinite(fame) || !Number.isFinite(storyChapter) || !Number.isFinite(defeatedRivals)) return reply({ error: "invalid_values" }, 400, headers);
      const record = { found: true, money, inventory, fame, storyChapter, defeatedRivals, revision: Math.max(0, Math.floor(Number(data.revision) || 0)), updatedAt: new Date().toISOString() };
      await env.DIVA_SAVE.put(id, JSON.stringify(record));
      return reply({ ok: true, ...record }, 200, headers);
    }
    return reply({ error: "method_not_allowed" }, 405, headers);
  }
};
function reply(data, status, headers) {
  return new Response(JSON.stringify(data), { status, headers });
}

/* ==========================================================================
   Gift Hunt online leaderboard (Cloudflare Worker + D1 database, free tier)
   The Unity game (unity/) posts finished runs here and reads the top scores back.
   Until you deploy it, the game keeps scores on each device only.

   Deploy (free Cloudflare account, about 10 minutes):
     1. npm create cloudflare@latest ug-leaderboard -- --type hello-world
        (choose JavaScript, no git, don't deploy yet)
     2. cd ug-leaderboard and replace src/index.js with this file
     3. npx wrangler d1 create ug-leaderboard
        It prints a "d1_databases" block. Paste it into wrangler.jsonc (or wrangler.toml)
        and make sure the binding is called DB.
     4. In the same file add a variable:
          ALLOWED_ORIGINS = "http://alive-school.me,https://maxorleans55.github.io,https://localhost,capacitor://localhost"
        (your site + the Android app (https://localhost) + the iOS app (capacitor://localhost))
     5. npx wrangler deploy      -> copy the https://ug-leaderboard.<you>.workers.dev URL
     6. Put that URL in the Unity game: unity/Assets/GiftHunt/Scripts/GHCore.cs
          public static string LeaderboardUrl = "https://ug-leaderboard.<you>.workers.dev";
   The table is created automatically on the first request. Native apps send no Origin header and are always allowed;
   a browser (WebGL build) must come from one of ALLOWED_ORIGINS.

   API
     GET  /scores?limit=10   -> { scores: [{ name, score, level, date }] }   (best score per name)
     POST /scores            <- { name, score, level, levels, gifts, seconds }
                             -> { ok: true, rank }
   ========================================================================== */

// Highest score a run can possibly reach by each level, from the game's level settings (GHLevels in GHCore.cs)
// (gifts x 100 x combo 5, stars x 500 x 5, clocks x 50, and the full time bonus at 20 points a second).
const LEVELS = [
  { gifts: 8, stars: 0, clocks: 1, time: 60 }, { gifts: 10, stars: 1, clocks: 2, time: 85 },
  { gifts: 12, stars: 1, clocks: 2, time: 95 }, { gifts: 15, stars: 2, clocks: 3, time: 125 },
  { gifts: 8, stars: 1, clocks: 1, time: 90 }, { gifts: 10, stars: 1, clocks: 2, time: 100 },
  { gifts: 12, stars: 1, clocks: 2, time: 110 }, { gifts: 15, stars: 2, clocks: 3, time: 135 }
];
const levelMax = l => l.gifts * 500 + l.stars * 2500 + l.clocks * 50 + (l.time + l.clocks * 8) * 20;
const maxScoreAt = level => LEVELS.slice(0, level).reduce((s, l) => s + levelMax(l), 0);

const BLOCKED = /(fuck|shit|bitch|cunt|nigg|faggot|porn|pussy|asshole)/i;

let ready = false;
async function init(db) {
  if (ready) return;
  await db.prepare(`CREATE TABLE IF NOT EXISTS scores (
      id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, score INTEGER NOT NULL, level INTEGER NOT NULL,
      levels INTEGER, gifts INTEGER, seconds INTEGER, client TEXT, created INTEGER NOT NULL)`).run();
  await db.prepare("CREATE INDEX IF NOT EXISTS scores_score ON scores(score DESC)").run();
  await db.prepare("CREATE INDEX IF NOT EXISTS scores_client ON scores(client, created)").run();
  ready = true;
}

async function sha(text) {
  const buf = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text));
  return [...new Uint8Array(buf)].slice(0, 12).map(b => b.toString(16).padStart(2, "0")).join("");
}

const TOP_SQL = `SELECT name, score, level, created FROM (
    SELECT name, score, level, created, ROW_NUMBER() OVER (PARTITION BY lower(name) ORDER BY score DESC, created ASC) AS rn FROM scores
  ) WHERE rn = 1 ORDER BY score DESC, created ASC LIMIT ?`;

export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin") || "";
    const allowed = String(env.ALLOWED_ORIGINS || "").split(",").map(s => s.trim()).filter(Boolean);
    const cors = {
      "Access-Control-Allow-Origin": allowed.includes(origin) ? origin : (allowed[0] || "*"),
      "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type",
      "Vary": "Origin"
    };
    const json = (obj, status = 200, extra = {}) =>
      new Response(JSON.stringify(obj), { status, headers: { "Content-Type": "application/json", ...cors, ...extra } });

    if (request.method === "OPTIONS") return new Response(null, { status: 204, headers: cors });
    const url = new URL(request.url);
    if (url.pathname !== "/scores") return json({ error: "Not found" }, 404);
    if (!env.DB) return json({ error: "The DB database binding is missing" }, 500);
    if (allowed.length && origin && !allowed.includes(origin)) return json({ error: "Origin not allowed" }, 403);
    await init(env.DB);

    if (request.method === "GET") {
      const limit = Math.max(1, Math.min(50, parseInt(url.searchParams.get("limit") || "10", 10) || 10));
      const { results } = await env.DB.prepare(TOP_SQL).bind(limit).all();
      const scores = (results || []).map(r => ({ name: r.name, score: r.score, level: r.level, date: new Date(r.created).toISOString().slice(0, 10) }));
      return json({ scores }, 200, { "Cache-Control": "public, max-age=15" });
    }

    if (request.method !== "POST") return json({ error: "Method not allowed" }, 405);
    let body;
    try { body = await request.json(); } catch (e) { return json({ error: "Invalid JSON" }, 400); }

    const name = String(body.name || "").replace(/[^\p{L}\p{N} ._\-']/gu, "").replace(/\s+/g, " ").trim().slice(0, 16);
    const score = Math.floor(Number(body.score));
    const level = Math.floor(Number(body.level));
    const levels = Math.max(0, Math.min(8, Math.floor(Number(body.levels) || 0)));
    const gifts = Math.max(0, Math.min(200, Math.floor(Number(body.gifts) || 0)));
    const seconds = Math.max(0, Math.min(86400, Math.floor(Number(body.seconds) || 0)));

    if (name.length < 2) return json({ error: "Name must be 2 to 16 letters" }, 400);
    if (BLOCKED.test(name.replace(/[^a-z]/gi, ""))) return json({ error: "Please choose a different name" }, 400);
    if (!(level >= 1 && level <= LEVELS.length)) return json({ error: "Invalid level" }, 400);
    if (!(score >= 0 && score <= maxScoreAt(level))) return json({ error: "Score not possible" }, 400);
    if (score > 0 && seconds < 10) return json({ error: "Run too short" }, 400);

    // At most 6 scores a minute from one visitor (IP is hashed, never stored)
    const client = await sha((request.headers.get("CF-Connecting-IP") || "unknown") + "|" + (env.SALT || "legon"));
    const now = Date.now();
    const recent = await env.DB.prepare("SELECT COUNT(*) AS n FROM scores WHERE client = ? AND created > ?").bind(client, now - 60000).first();
    if (recent && recent.n >= 6) return json({ error: "Too many scores, try again in a minute" }, 429);

    await env.DB.prepare("INSERT INTO scores (name, score, level, levels, gifts, seconds, client, created) VALUES (?, ?, ?, ?, ?, ?, ?, ?)")
      .bind(name, score, level, levels, gifts, seconds, client, now).run();
    const better = await env.DB.prepare(`SELECT COUNT(*) AS n FROM (
        SELECT lower(name) AS k, MAX(score) AS best FROM scores GROUP BY lower(name)) WHERE best > ?`).bind(score).first();
    return json({ ok: true, rank: (better ? better.n : 0) + 1 });
  }
};

/* ==========================================================================
   Legon AI Guide: optional AI proxy (Cloudflare Worker)
   Lets the in-app guide answer open-ended questions with Claude, while your
   API key stays secret on the server (never put an API key in the website).

   Deploy (free Cloudflare account):
     1. npm create cloudflare@latest legon-guide -- --type hello-world
     2. Replace the generated src/index.js with this file
     3. npx wrangler secret put ANTHROPIC_API_KEY      (paste your key from console.anthropic.com)
     4. In wrangler.toml / wrangler.jsonc add a variable:
          ALLOWED_ORIGINS = "http://alive-school.me,https://maxorleans55.github.io,https://localhost,capacitor://localhost"
        (your site + the Android app (https://localhost) + the iOS app (capacitor://localhost))
     5. npx wrangler deploy      -> copy the https://legon-guide.<you>.workers.dev URL
     6. Put that URL in ug-guide.js:  UG_GUIDE_CONFIG.endpoint = "https://legon-guide.<you>.workers.dev"

   Costs: each question is one small Claude request (billed to your Anthropic account).
   Set a monthly spend limit in the Anthropic console.
   ========================================================================== */

const SYSTEM = `You are the friendly AI tour guide inside "Christmas at Legon", a 3D Christmas experience.
It has two modes: a snowy fantasy Christmas village, and "Real Legon", a 3D model of the University of Ghana's Legon campus in Accra built from OpenStreetMap data.
The app is an independent student project, not an official University of Ghana product.

Reply ONLY with a JSON object, no other text:
{"reply": "<your answer, at most 80 words, warm and clear>", "action": {"fly": "<place key>"} }
Include "action" only when the visitor wants to go to or see one of the listed places; otherwise omit it.

Rules:
- Use only the place keys you are given.
- Keep facts modest and accurate. If you are not sure about a detail (dates, names, rankings), say you're not certain and suggest the university's website.
- No personal data, no exam answers or admissions advice beyond pointing to official university sources.
- Be festive but not silly. Ghanaian greetings like "Akwaaba" are welcome.`;

export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin") || "";
    const allowed = String(env.ALLOWED_ORIGINS || "").split(",").map(s => s.trim()).filter(Boolean);
    const cors = {
      "Access-Control-Allow-Origin": allowed.includes(origin) ? origin : (allowed[0] || "*"),
      "Access-Control-Allow-Methods": "POST, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type",
      "Vary": "Origin"
    };
    const json = (obj, status = 200) => new Response(JSON.stringify(obj), { status, headers: { ...cors, "Content-Type": "application/json" } });

    if (request.method === "OPTIONS") return new Response(null, { headers: cors });
    if (request.method !== "POST") return json({ error: "Method not allowed" }, 405);
    if (allowed.length && !allowed.includes(origin)) return json({ error: "Forbidden" }, 403);
    if (!env.ANTHROPIC_API_KEY) return json({ error: "Server not configured" }, 500);

    let body;
    try { body = await request.json(); } catch (e) { return json({ error: "Bad request" }, 400); }
    const question = String(body.question || "").slice(0, 500).trim();
    if (!question) return json({ error: "Empty question" }, 400);
    const mode = body.mode === "real" ? "Real Legon (the real campus)" : "the Christmas village";
    const places = (Array.isArray(body.places) ? body.places : []).slice(0, 30)
      .map(p => `${String(p.key).slice(0, 20)} = ${String(p.name).slice(0, 60)}`).join("\n");
    const history = (Array.isArray(body.history) ? body.history : []).slice(-8)
      .map(m => `${m.role === "user" ? "Visitor" : "Guide"}: ${String(m.text || "").slice(0, 300)}`).join("\n");

    const prompt = `The visitor is currently in ${mode}.
Places they can fly to (key = name):
${places}

Recent conversation:
${history}

Visitor's new message: ${question}`;

    const res = await fetch("https://api.anthropic.com/v1/messages", {
      method: "POST",
      headers: {
        "x-api-key": env.ANTHROPIC_API_KEY,
        "anthropic-version": "2023-06-01",
        "content-type": "application/json"
      },
      body: JSON.stringify({
        model: env.MODEL || "claude-haiku-5-5",
        max_tokens: 400,
        system: SYSTEM,
        messages: [{ role: "user", content: prompt }]
      })
    });
    if (!res.ok) return json({ reply: "The AI service is busy right now. I can still take you anywhere or start a tour." }, 200);
    const data = await res.json();
    const text = ((data.content || []).find(c => c.type === "text") || {}).text || "";
    try {
      const m = text.match(/\{[\s\S]*\}/);
      const out = JSON.parse(m ? m[0] : text);
      const reply = String(out.reply || "").slice(0, 800);
      const fly = out.action && typeof out.action.fly === "string" ? out.action.fly.slice(0, 20) : null;
      return json(fly ? { reply, action: { fly } } : { reply });
    } catch (e) {
      return json({ reply: text.slice(0, 800) || "Sorry, I didn't catch that." });
    }
  }
};

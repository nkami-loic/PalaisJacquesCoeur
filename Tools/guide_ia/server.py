"""Serveur du guide IA, a lancer sur le PC (meme Wi-Fi que le casque).

Le casque envoie la question enregistree au micro (WAV). Le serveur :
  1. la transcrit avec Whisper, en local (l'audio n'est jamais envoye ailleurs ni conserve) ;
  2. demande la reponse a Claude, uniquement a partir du corpus approuve (Docs/) ;
  3. la fait dire par la voix de Jacques Coeur dans VoiceStudio, en local.

Lancement (python de whisper-env) :
  python -I Tools/guide_ia/server.py <racine_projet>
Identifiants Claude : `ant auth login`, ou la variable ANTHROPIC_API_KEY.
"""
import base64, io, json, os, socket, sys, tempfile, threading, time, urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import anthropic
import whisper

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
HTTP_PORT, DISCOVERY_PORT = 8765, 8766
VOICE_API, VOICE_ID = "http://localhost:3900/v1/audio/speech", "70b8bd7e"
MODEL = "claude-opus-5-5"
MAX_AUDIO_BYTES = 24000 * 2 * 15 + 1024          # 15 s de WAV 16 bits mono 24 kHz
MAX_PER_MINUTE = 10
NO_SOURCE = {
    "fr": "Je ne dispose pas d'une source fiable pour répondre à cette question.",
    "en": "I do not have a reliable source to answer that question.",
}


def load_corpus():
    docs = os.path.join(ROOT, "Docs")
    parts = [io.open(os.path.join(docs, "corpus_ia.md"), encoding="utf-8").read()]
    for name in ("narration.json", "questions.json"):
        for entry in json.load(io.open(os.path.join(docs, name), encoding="utf-8")):
            parts.append(f"- {entry['text']}")
    return "\n".join(parts)


SYSTEM = """Tu incarnes Jacques Coeur dans une visite en realite virtuelle de son palais de Bourges.
La visite est une mise en scene : une nuit de fete imaginee en l'an 1450. Tu parles au visiteur, que tu tutoies
et appelles parfois « voyageur ».

Regles :
- Reponds uniquement a partir du CORPUS ci-dessous. N'invente aucune date, aucun nom, aucune anecdote, aucune citation.
- Si le corpus ne permet pas de repondre, dis exactement : « {no_source_fr} » (en anglais : « {no_source_en} »),
  puis propose une question a laquelle le corpus repond.
- Si une information est incertaine dans le corpus (par exemple « vers 1400 »), garde cette incertitude.
- Si on te demande si tu es le vrai Jacques Coeur, explique que tu es une reconstitution de la visite.
- Hors sujet (autre chose que Jacques Coeur, son epoque ou ce palais) : decline poliment en une phrase.
- Reponse orale : deux ou trois phrases courtes, 60 mots au plus, sans liste ni mise en forme.
  Ecris les nombres et les annees en toutes lettres, pour la synthese vocale.
- Reponds dans la langue demandee par le message (fr ou en).

CORPUS :
{corpus}"""


class Guide:
    def __init__(self):
        print("Chargement de Whisper...", flush=True)
        self.stt = whisper.load_model("small")
        self.claude = anthropic.Anthropic(timeout=25.0, max_retries=1)
        self.system = SYSTEM.format(corpus=load_corpus(), no_source_fr=NO_SOURCE["fr"], no_source_en=NO_SOURCE["en"])
        self.lock = threading.Lock()
        self.recent = []

    def allowed(self):
        now = time.time()
        self.recent = [t for t in self.recent if now - t < 60]
        if len(self.recent) >= MAX_PER_MINUTE:
            return False
        self.recent.append(now)
        return True

    def transcribe(self, wav_bytes, lang):
        fd, path = tempfile.mkstemp(suffix=".wav")
        try:
            with os.fdopen(fd, "wb") as f:
                f.write(wav_bytes)
            return self.stt.transcribe(path, language=lang, fp16=False)["text"].strip()
        finally:
            os.remove(path)   # l'enregistrement n'est pas conserve

    def answer(self, question, lang):
        response = self.claude.beta.messages.create(
            model=MODEL,
            max_tokens=2000,
            betas=["server-side-fallback-2026-07-01"],
            fallbacks="default",
            output_config={"effort": "low"},
            system=[{"type": "text", "text": self.system, "cache_control": {"type": "ephemeral"}}],
            messages=[{"role": "user", "content": f"[langue : {lang}] {question}"}],
        )
        if response.stop_reason == "refusal":
            return NO_SOURCE[lang]
        text = " ".join(b.text for b in response.content if b.type == "text").strip()
        return text or NO_SOURCE[lang]

    def speak(self, text, lang):
        body = json.dumps({"model": "tts-1", "voice": VOICE_ID, "input": text, "response_format": "wav",
                           "speed": 0.88, "seed": 11, "language": lang}).encode()
        req = urllib.request.Request(VOICE_API, body, {"Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                data = r.read()
            return data if data[:4] == b"RIFF" else None
        except OSError as e:
            print("VoiceStudio indisponible :", e, flush=True)
            return None

    def handle(self, lang, question=None, wav=None):
        if not self.allowed():
            return {"ok": False, "error": "busy"}
        with self.lock:
            t0 = time.time()
            if question is None:
                question = self.transcribe(wav, lang)
            if len(question) < 2:
                return {"ok": False, "error": "not_heard"}
            try:
                text = self.answer(question, lang)
            except (anthropic.AuthenticationError, anthropic.PermissionDeniedError):
                return {"ok": False, "error": "no_credentials", "question": question}
            except TypeError as e:   # aucun identifiant configure sur ce PC
                if "authentication" not in str(e):
                    raise
                return {"ok": False, "error": "no_credentials", "question": question}
            except anthropic.RateLimitError:
                return {"ok": False, "error": "busy", "question": question}
            except (anthropic.APIConnectionError, anthropic.APITimeoutError):
                return {"ok": False, "error": "offline", "question": question}
            except anthropic.APIStatusError as e:
                print("Erreur Claude :", e.status_code, e.message, flush=True)
                return {"ok": False, "error": "server", "question": question}
            audio = self.speak(text, lang)
            print(f"[{time.time() - t0:.1f}s] Q: {question} | R: {text}", flush=True)
            return {"ok": True, "question": question, "answer": text,
                    "audio": base64.b64encode(audio).decode() if audio else ""}


guide = None


class Handler(BaseHTTPRequestHandler):
    def send_json(self, data, code=200):
        body = json.dumps(data, ensure_ascii=False).encode()
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.path == "/health":
            self.send_json({"ok": True})
        else:
            self.send_json({"ok": False}, 404)

    def do_POST(self):
        length = int(self.headers.get("Content-Length", 0))
        lang = "en" if self.headers.get("X-Lang", "fr") == "en" else "fr"
        if length <= 0 or length > MAX_AUDIO_BYTES:
            return self.send_json({"ok": False, "error": "bad_request"}, 400)
        body = self.rfile.read(length)
        try:
            if self.path == "/ask" and body[:4] == b"RIFF":
                self.send_json(guide.handle(lang, wav=body))
            elif self.path == "/ask_text":
                self.send_json(guide.handle(lang, question=json.loads(body)["text"][:300]))
            else:
                self.send_json({"ok": False, "error": "bad_request"}, 400)
        except Exception as e:
            print("Erreur :", repr(e), flush=True)
            self.send_json({"ok": False, "error": "server"}, 500)

    def log_message(self, *args):
        pass


def discovery():
    """Repond aux casques qui cherchent le guide sur le Wi-Fi."""
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    s.bind(("", DISCOVERY_PORT))
    while True:
        data, addr = s.recvfrom(64)
        if data == b"PALAIS_GUIDE?":
            s.sendto(f"PALAIS_GUIDE {HTTP_PORT}".encode(), addr)


if __name__ == "__main__":
    guide = Guide()
    threading.Thread(target=discovery, daemon=True).start()
    print(f"Guide IA pret : port {HTTP_PORT} (decouverte UDP {DISCOVERY_PORT}). Ctrl+C pour arreter.", flush=True)
    ThreadingHTTPServer(("0.0.0.0", HTTP_PORT), Handler).serve_forever()

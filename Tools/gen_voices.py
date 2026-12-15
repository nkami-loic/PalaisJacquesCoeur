"""Genere les voix du guide avec VoiceStudio (voix Theo) et garde, pour chaque replique,
la meilleure de 3 prises selon la transcription Whisper.

Usage (python de whisper-env) :
  python -I Tools/gen_voices.py <racine_projet> [ids...]
"""
import difflib, io, json, os, re, sys, urllib.request
import whisper

ROOT = sys.argv[1]
ONLY = set(sys.argv[2:])
API = "http://localhost:3900/v1/audio/speech"
VOICE = "70b8bd7e"
SEEDS = [11, 23, 47]
OUT = os.path.join(ROOT, "Assets", "Audio", "Voix")
TMP = os.path.join(ROOT, "Temp", "voix")
os.makedirs(OUT, exist_ok=True)
os.makedirs(TMP, exist_ok=True)


def items():
    for name in ("narration.json", "questions.json", "pois.json", "personnages.json"):
        for entry in json.load(io.open(os.path.join(ROOT, "Docs", name), encoding="utf-8")):
            voice = entry.get("voice", VOICE)
            yield entry["id"], "fr", entry["text"], voice
            yield entry["id"] + "_en", "en", entry["text_en"], voice


def norm(s):
    s = s.lower().replace("cœur", "coeur")
    return re.sub(r"[^a-z0-9àâçéèêëîïôûùüÿœ ]+", " ", s).split()


def speak(text, lang, seed, path, voice=VOICE):
    body = json.dumps({"model": "tts-1", "voice": voice, "input": text, "response_format": "wav",
                       "speed": 0.88, "seed": seed, "language": lang}).encode()
    req = urllib.request.Request(API, body, {"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=600) as r:
        data = r.read()
    if data[:4] != b"RIFF":
        raise RuntimeError(data[:300])
    open(path, "wb").write(data)


model = whisper.load_model("small")
for key, lang, text, voice in items():
    if ONLY and key not in ONLY:
        continue
    if not ONLY and os.path.exists(os.path.join(OUT, key + ".wav")):
        continue
    best = (-1, None)
    for seed in SEEDS:
        path = os.path.join(TMP, f"{key}_{seed}.wav")
        speak(text, lang, seed, path, voice)
        heard = model.transcribe(path, language=lang)["text"]
        score = difflib.SequenceMatcher(None, norm(text), norm(heard)).ratio()
        print(f"{key} seed {seed}: {score:.2f} | {heard.strip()[:90]}", flush=True)
        if score > best[0]:
            best = (score, path)
        if score > 0.97:
            break
    os.replace(best[1], os.path.join(OUT, key + ".wav"))
    print(f"==> {key}: {best[0]:.2f}", flush=True)

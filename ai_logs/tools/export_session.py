"""Exports one Claude Code session (Illia's replay session) to JSON Lines: the user's messages, Claude's replies and tool calls.
Left out: the model's reasoning (thinking blocks), tool outputs, and the app's system context."""
import json, os, re, sys

source, target = sys.argv[1], sys.argv[2]
HOME = os.path.expanduser("~")
EMAIL = re.compile(r"[\w.+-]+@[\w-]+\.[\w.]+")
IMAGES = [
    "../docs/diagrams/2026-12-20_target-structure_r1-r2_hand-drawn.jpg",
    "../docs/diagrams/2026-12-20_target-structure_r3_hand-drawn.jpg",
    "../docs/diagrams/2026-12-21_target-structure_r4-r5_hand-drawn.jpg",
    "../docs/diagrams/2026-12-21_target-structure_r6_hand-drawn.jpg",
]

def clean(text):
    text = re.sub(r"<system-reminder>.*?</system-reminder>", "", text, flags=re.S)
    text = re.sub(r'<pasted_content id="[^"]*">', "<pasted_content>", text)
    text = re.sub(r'</pasted_content id="[^"]*">', "</pasted_content>", text)
    return text.replace(HOME, "~").strip()

def clean_value(value):
    dumped = json.dumps(value, ensure_ascii=False).replace(HOME, "~")
    return json.loads(dumped)

records, images, user_count, seq = [], 0, 0, 0
for line in open(source, encoding="utf-8"):
    entry = json.loads(line)
    kind, message = entry.get("type"), entry.get("message")
    if kind not in ("user", "assistant") or entry.get("isMeta") or entry.get("isSidechain") or not isinstance(message, dict):
        continue
    content = message.get("content")
    blocks = [{"type": "text", "text": content}] if isinstance(content, str) else content or []
    time = entry.get("timestamp")
    if kind == "user":
        texts, pictures = [], []
        for block in blocks:
            if block.get("type") == "text":
                texts.append(clean(block["text"]))
            elif block.get("type") == "image":
                pictures.append(IMAGES[images] if images < len(IMAGES) else "(image)")
                images += 1
        text = "\n".join(t for t in texts if t)
        if not text and not pictures:
            continue  # tool results and system context only
        user_count += 1
        seq += 1
        record = {"seq": seq, "time": time, "from": "Illia", "kind": "message", "text": text}
        if pictures:
            record["images"] = pictures
        records.append(record)
    else:
        for block in blocks:
            if block.get("type") == "text" and block["text"].strip():
                seq += 1
                records.append({"seq": seq, "time": time, "from": "Claude", "kind": "reply", "text": block["text"].replace(HOME, "~")})
            elif block.get("type") == "tool_use":
                seq += 1
                records.append({"seq": seq, "time": time, "from": "Claude", "kind": "tool_call", "tool": block["name"], "input": clean_value(block.get("input", {}))})
            # thinking blocks: left out on purpose

with open(target, "w", encoding="utf-8") as out:
    for record in records:
        line = json.dumps(record, ensure_ascii=False)
        line = EMAIL.sub(lambda m: m.group(0) if m.group(0).endswith(("anthropic.com", ".md", ".cs", ".json", ".jpg")) else "[email removed]", line)
        out.write(line + "\n")
print(f"{len(records)} records: {user_count} messages from Illia, "
      f"{sum(r['kind']=='reply' for r in records)} replies, {sum(r['kind']=='tool_call' for r in records)} tool calls, {images} images")

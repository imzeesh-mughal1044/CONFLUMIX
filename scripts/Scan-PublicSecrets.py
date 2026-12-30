"""Small redacted worktree guard. Supplements, never replaces, full secret scanning."""
import base64
import json
import re
import subprocess
from pathlib import Path

# Read-only index/worktree enumeration. No history, remote, credential or Git write.
listed = subprocess.run(["git", "ls-files", "--cached", "--others", "--exclude-standard", "-z"],
                        check=True, capture_output=True).stdout.decode("utf-8").split("\0")
findings, reviewed = [], 0
for filename in filter(None, listed):
    path = Path(filename)
    if not path.is_file() or path.stat().st_size > 2 * 1024 * 1024:
        continue
    if path.suffix.lower() not in {".cs", ".ts", ".tsx", ".js", ".cjs", ".mjs", ".py", ".ps1", ".json", ".md", ".yaml", ".yml", ".toml", ".txt", ".example", ".sql", ".csv", ".xml", ".config", ".ini", ".csproj", ".props", ".targets"}:
        continue
    text = path.read_text(encoding="utf-8-sig", errors="replace")
    reviewed += 1
    matches = [(m.start(), "Supabase secret key") for m in re.finditer(r"sb_secret_[A-Za-z0-9_-]{24,}", text)]
    matches += [(m.start(), "Private key material") for m in re.finditer(r"-----BEGIN [A-Z ]*PRIVATE KEY-----\s+[A-Za-z0-9+/=\r\n]{64,}", text)]
    for match in re.finditer(r"eyJ[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}", text):
        try:
            payload = match.group().split(".")[1]
            claims = json.loads(base64.urlsafe_b64decode(payload + "=" * (-len(payload) % 4)))
            if claims.get("role") in {"service_role", "supabase_admin"}:
                matches.append((match.start(), "Privileged Supabase JWT"))
        except (ValueError, TypeError, UnicodeError):
            pass
    for offset, kind in matches:
        findings.append({"file": filename, "line": text.count("\n", 0, offset) + 1, "category": kind})
print(json.dumps({"reviewed_text_files": reviewed, "findings": findings,
                  "limitation": "Pattern guard only; no values printed. Does not certify history, arbitrary passwords, provider logs, or all secret formats."}, indent=2))
raise SystemExit(1 if findings else 0)

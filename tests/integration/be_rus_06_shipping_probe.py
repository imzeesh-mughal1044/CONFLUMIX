"""Read-only policy and quote capability probe using approved local test seller."""
import json,os,sys
from pathlib import Path
demo=Path(os.environ["CONFLUMIX_DEMO_DIR"]);sys.path.insert(0,str(demo/"scripts"))
from conflumix_demo import Client  # noqa: E402
base=Client();creds=json.loads((demo/"relay"/"credentials.local.json").read_text(encoding="utf-8"))
seller=Client(env={**base.env,**creds}).login()
policy=seller.api_ok("/api/seller/reuse/shipping")
print(f"relay_shipping_configured={policy['configured']}")
if policy['configured']:
 print(f"relay_shipping_method={policy['method']};coverage={policy['coverage']}")

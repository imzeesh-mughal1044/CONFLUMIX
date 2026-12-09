# BE-NPM-05 imported private drafts (deployed, 2026-12-08)

Supabase MCP applied `20261208182054_be_npm_05_import_drafts.sql` to project
`ddjwwkhvtcmuwkjjukbk` as hosted version `20261208182054`. It permits a
private draft with only a title: price, stock quantity and category may be
NULL, rather than misrepresented as zero or a fabricated category. Publication
still requires a category, positive price and non-null stock. Existing product
and seller ownership constraints remain. An import operation ID plus source
row uniquely identifies an imported draft; the operation/audit tables record
accepted products. The browser roles remain revoked from app tables.

Preflight found the expected old category constraint, no version or index
collision, zero incompatible published rows, and no browser-role access.
Postflight confirmed nullable price/stock, paired import source fields, the
published-only check, FK, indexes, and unchanged restricted API role access.
The 32 pre-existing listings remained intact at migration postflight.
Authenticated live acceptance subsequently created exactly three explicitly
authorized, tagged demonstration drafts via two import operations. Supabase MCP
verified their draft status, nullable fields, imputed numeric values and two
completed import audits (one and two items). API replay of each operation
returned the original IDs without duplicates. A two-product relative-price
operation and its rollback each retained two audit items; authenticated reads
confirmed both original prices were restored. Draft CSV export included all
three IDs. Their IDs and operation IDs are recorded in the isolated
`F:\CONFLUMIX-DEMO\manifest.json`. Two-account authorization and browser
visualization checks remain pending because no second authorized test account
or browser-control capability was available in this session.

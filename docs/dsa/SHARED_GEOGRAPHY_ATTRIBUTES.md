# Shared geography and typed attributes — implementation evidence

This checkpoint describes implemented operations and their limits. It is not final
acceptance of all location, attribute, marketplace or authenticated workflows.

| Operation | Actual structure and cost |
| --- | --- |
| Candidate validation | `tools/validate_location_candidates.py`: ID dictionaries, parent adjacency, iterative path/cycle handling and descendant quarantine. Expected O(V+E) time/space; same-name buckets retain distinct records. |
| Hosted publication | Validated staging, deterministic UUIDv5 checks, topological peeling, serial transaction lock and atomic parent-preserving publication.149,680 places and249,693 aliases actually published. |
| Geographic traversal | PostgreSQL adjacency plus separately reviewed memberships. Recursive UNION deduplicates converging paths and terminates repeated IDs. Output-sensitive to reachable vertices/edges; indexed parent/reverse lookups. |
| Geographic search | NFKC and generated Unicode case folding match the importer; prefix/contains/alias candidate sets use existing B-tree and pg_trgm indexes. Deterministic relevance/population/name/UUID ordering. Offset pagination is bounded but later pages are not constant-time. |
| Search measurement | One measured Lahore contains/alias query improved from4291.902ms to29.929ms after indexed candidate unions. This is not a p95 or a claim all query shapes meet the same latency. |
| Public scope | Parameterized descendant membership is evaluated inside existing domain SQL before count/pagination and before analytical export. Remote FORGE eligibility remains explicit. Unknown legacy locations are not guessed. |
| Matching location evidence | `GeographicMatching.Scores`: batched candidate IDs/locations, one descendant closure and reverse ancestor closure. Within-scope is1; known outside is0; broader/missing/retired evidence is unknown. No per-candidate DB round trip or physical delivery inference. |
| Typed value checks | `TypedAttributes`: bounded scalar/array/object checks, exact decimal parsing, dimension-aware conversion, required/choice/precision guards. O(k) in submitted components/options; measurements have fixed small component counts. |
| Historical compatibility | TROVE identical-value retention uses the actual authorized listing ID and saved JSON equality, not a caller-controlled client ID. New values use versioned definition metadata and decimal JSON canonicalization. |
| Unit comparisons | Explicit structured measurements normalize through declared units. Legacy HAVEN GB/TB historically use binary factors; new GB/TB use SI and explicit GiB/TiB. Mixed conventions stay unconfirmed, never silently rewritten. |
| Report compilation | `tools/compile_attribute_classification.py` maps23 TROVE,35 RELAY and40 FORGE classifications to existing stable taxonomy IDs; explicit aliases preserve TVs/Research names. Generic fabric dimensions are narrowly assigned to Fabric. Common protected fields and schema recommendations are excluded. |
| Client request ordering | Debounce, AbortController and revision-aware effects prevent stale location results from replacing newer selections. This is request coordination, not an academic sorting algorithm. |

Reference SQL is in `docs/database/migrations/SHARED_GEOGRAPHY.sql` and
`SHARED_GEOGRAPHY_SEARCH.sql`; applied canonical migrations remain immutable.
No full dataset is shipped to the browser. Public metadata does not expose private
addresses, source import permissions, actor credentials or business-table access.

Data Science remains descriptive: existing Python readers receive geographically
scoped eligible records; charts retain genuine empty/failure distinctions. Master
catalogue counts are coverage, not marketplace demand. Missing locations/attributes
are not imputed into operational records. Typed metadata coverage, remaining mode
persistence, analytical consumers and authenticated regression are still in progress.

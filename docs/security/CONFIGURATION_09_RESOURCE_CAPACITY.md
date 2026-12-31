# Configuration09 resource capacity

31 December2026. **Do not install ClamAV on the measured workload or enable
mandatory upload scanning.** No installation, definitions download, Docker,
subscription or additional background service was performed.

## Actual bounded measurements

Windows CIM/process measurements are point samples, not a stress test or reserved
capacity. Initial06:19:42Z:8072MiB physical,885MiB available,8 logical processors,
18% CPU load. At06:24:56Z after isolated builds:

| Resource | Measurement |
|---|---:|
| Total / available physical memory |8072 /941MiB|
| Logical processors / sampled CPU utilization |8 /18%|
| C: free / total |23.00 /117.41GiB|
| F: free / total |177.54 /195.31GiB|
| Web listener node23688 working set / private bytes |75.53 /684.49MiB|
| API18936 working set / private bytes |109.07 /130.11MiB|
| Analytics Python19720 working set / private bytes |28.98 /335.95MiB|

Private bytes and resident working set differ and must not be added as physical
RAM. These are listener processes, not all browser, compiler or child-process
memory. Available host memory includes competition from other applications.
Later API PIDs change during owned restarts; final health evidence is authoritative.
Raw sanitized measurements: `evidence/CONFIGURATION_09_CAPACITY.json`.

No clamd, clamscan, freshclam or Docker command was found in the inspected Windows
PATH, and no ClamAV Windows service was found. This does not prove no binary exists
anywhere on disk. No broad filesystem/signature-database search or WSL startup was
performed. WinDefend is running; metadata reports antivirus and real-time
protection enabled, definitions last updated31 December02:19:41 +05:00. This is
host status, not a successful application upload scan or permission to run EICAR.

## Engine options and costs

| Option | Resource / operational implications | Privacy and applicability | Current decision |
|---|---|---|---|
| Existing clamd adapter + ClamAV | Engine memory, definitions updates/reload peaks, disk and operator maintenance; warm daemon avoids loading engine per file | Loopback INSTREAM only; raw clamd TCP has no authentication/TLS | No installed application engine; capacity approval required |
| One-shot clamscan | Loads signatures for each process; startup/CPU latency and peak RAM still matter; process concurrency must be bounded | Local only after approved temp ACLs, exit-code mapping and failure handling | No installation; not a low-memory workaround |
| Existing Windows Defender | Existing Windows-only service; bounded on-demand integration would require reviewed process invocation, outcome parsing, remediation/sample-submission settings and private staging | Not portable to current Linux Render container; host real-time protection alone does not certify uploads | No adapter activation or signature fixture run |
| Private remote engine | Additional host, authenticated encrypted channel, queue, uptime and operating costs; current adapter deliberately rejects remote clamd | Private documents leave the API host; needs approved trust, retention and channel | No provider selected or contacted |
| Public multi-engine submission | Account/usage costs and external retention/sharing policies | Private uploaded documents may be disclosed | Not used or approved |
| Type/signature checks only | Small bounded local CPU/memory; no signature database | No malware verdict; supported validation only | Implemented, explicitly not-scanned |

ClamAV's current guidance recommends at least3GiB RAM, a2GHz CPU and5GiB free
disk in addition to other workloads. [Official requirements](https://docs.clamav.net/).
Its container documentation recommends3GiB minimum/4GiB preferred and describes
signature loading above1.2GiB and reload peaks above2.4GiB.
[Memory/reload reference](https://docs.clamav.net/manual/Installing/Docker.html).
With941MiB free, measured shortfall against3GiB alone is2131MiB, before API,
browser, scanner file work or safety margin. Disk capacity is adequate for the
recommendation, but no actual definition size, installed footprint, cold start,
scan latency or update time was measured. Those are acceptance prerequisites,
not fabricated benchmarks. Open-source engine software has no subscription fee;
compute, storage, updates, bandwidth and maintenance are not resource-free.

## Existing buffering and new bounds

Kestrel caps API bodies at8MiB; lower endpoint limits are applied before form
parsing. File bodies remain5MiB, at most eight form files, two multipart requests
in flight and no waiting queue. Form memory threshold is64KiB; larger ASP.NET
buffers use the runtime temporary directory and request-completion disposal.
Header count/size, boundary length, field count and field value length are bounded.
The new guard and direct-object verifier each have30s deadlines; scanner input is
chunked16KiB with one active engine request and a2–30s engine timeout.

Validation still materializes bounded arrays and existing endpoint implementations
copy files again. Two admitted multipart requests can carry up to16MiB aggregate
request bodies; this is not a whole-process RAM ceiling. Per-file copies can
temporarily approach10MiB each, plus form buffers, CLR overhead and existing
endpoint copies. Direct-object verification independently admits two5MiB reads;
it does not share a four-slot DB pool lease while downloading/scanning. These are
bounded resource improvements, not an all-service memory benchmark. OS temp ACLs,
disk quota/orphan cleanup after crashes and per-host stress acceptance remain open.

No server endpoint extracts archives, renders PDFs, decodes images or transcodes
video. Browser ExcelJS XLSX loading remains a compressed-workbook memory/CPU gap:
compressed file and row limits do not cap inflated ZIP structures. A cancellable
worker plus enforced expanded-content limits needs a separate tested change;
this task does not certify archive-bomb resistance or silently remove XLSX.

## Render and Vercel implications

Existing `deploy/api.Dockerfile` is Linux ASP.NET, non-root, platform PORT; it has
no engine/signatures. Analytics is a separate single-worker FastAPI image, not a
malware host. No container build was claimed because Docker is absent. A512MiB
API/scanner configuration cannot meet the cited engine memory guidance. Adding
clamd to the API image is not an approved or validated free-tier solution.

Render Free storage is ephemeral and no persistent disk is available there.
Definitions would need maintained provisioning on startup; durable quarantine must
remain in approved persistent Storage, never the container filesystem. Render
provides750 free instance-hours per workspace/month, shared by services; existing
two24/7 services already exceed that in a full31-day month (1488 hours), before
any scanner. A third24/7 scanner would imply2232 hours and still needs sufficient
RAM. Actual account allocation/quotas are unverified; no purchase is authorized.
[Current Render limits](https://render.com/docs/free).

Vercel is not a persistent clamd host. Its default Function request body cap is
4.5MB; current5MiB uploads must not be silently routed through a Hobby Function
and assumed compatible. The larger-body opt-in documented for paid performance
configurations is not selected. Preserve current direct API/Storage paths until
a compatible authenticated staging design is approved. Global BFF remains OFF.
[Current Function limits](https://vercel.com/docs/functions/limitations).

No paid plan, credits-based purchase or provider substitution was initiated.
Resource approval must precede installation, signature downloads and genuine-engine
acceptance; no mandatory scanning switch may be turned on merely to claim completion.

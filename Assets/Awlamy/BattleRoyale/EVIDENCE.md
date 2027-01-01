# Evidence for 31 Dec 2026 (closing record)

| Claim | Evidence | Value |
|---|---|---|
| Logic tests pass | `evidence/test-run-20261231-1716.log`, 12 suites, rc=0 on every one | **150/150 checks, 0 failing suites** |
| C# is structurally sound | `evidence/structural_check.py` (braces/parens/brackets outside strings and comments, namespace/class present, no merge markers) | **24 files checked, 0 issues** |
| Code volume | `find ... -name '*.cs'` | **24 files, 1,753 lines** (ours) + 36 vendor files in the zip |
| Delivery pack intact | `unzip -t`, extraction, tests re-run from the extracted copy | **zip OK, 113 extracted files, tests pass from the extract** |
| Pack fingerprint | `sha256sum` | `66b3dcd3f42f4daac291cd9389caa0bee22c9e2cbac072369105964542ca95e9` |
| Donor research | `donors.md`, `revive-search-log.md`, `benchmark.md` | 14 repos opened, ~5,400 .cs read, 0 licensed revive donors |

## What is NOT proven (no environment for it)
- No C# compiler on this box (no Unity, no dotnet/mono) -> **not compiled**.
- No Android SDK/NDK, 2 GB RAM, 1 vCPU -> **no APK, no build size**.
- No Unity editor -> the two editor menus (Bake 100 Spawn Points, Make Vehicle) are **not executed**.

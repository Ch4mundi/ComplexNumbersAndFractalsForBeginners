# Phase 1 Plan 05: Publish Script Summary

**`scripts/publish.sh` tests, builds, checks and zips a self-contained win-x64 package with its own instructions for IIS in about 25 seconds. The first package, 0.1.0, exists and could be installed**

## Accomplishments
- One command produces `publish/fractals-win-x64` (131 MB) and its zip (59 MB), with .NET 10.0.16 inside. A visitor downloads about 2.4 MB of it once
- The script refuses source that is not committed, failing tests, and a package that is incomplete or not meant for the server
- `DEPLOY.txt` is part of every package: first installation, update, check, troubleshooting, rollback

## Files Created/Modified
- `scripts/publish.sh` - Test, clean build, publish, check, zip. `--check <folder>` only checks a package that already exists
- `scripts/DEPLOY.template.txt` - Becomes `DEPLOY.txt`, with version, commit, date and runtime filled in

## Decisions Made
- Script and checks are those of the Fourier project (its commit `0b71847`), only names and base path differ. Fewer surprises with two apps on one server
- The guide says to open the check page on one's own computer. On a server without a graphics card, the two checks for it can fail although the installation is fine

## Deviations from Plan

None.

## Verification

| Check | Result |
|-------|--------|
| `scripts/publish.sh` | "Done", 328 tests passed, package passed its checks |
| Source that is not committed, a failing test, an unknown option | Refused, nothing was built |
| Eleven copies of the package with one fault each | All refused: no web.config, Development settings, wrong base path, missing .br file, no exe, no IIS module, out-of-process, debug symbols, old runtime, no culture data, no asset list |
| Zip | No errors, no macOS files, exactly the files of the folder |
| Web files from the zip, served by a local build of the same commit in Production | Probe passed for `/en/check` and `/de/check`, also with the graphics card |
| `.wasm` and `.js` | Arrive with Brotli, the right type, and may be kept for a year |
| `git status` after the run | Clean, `publish/` is ignored |

## What this cannot prove
- That the app starts under IIS. The Windows program does not run on this Mac, only its web files were tested
- That files with a fingerprint in their name arrive below an IIS sub-application. The Fourier project has not been deployed yet either. Whichever app is installed first answers this for both

## Next Phase Readiness
- Phase 1 is complete: library, shell, plane, fractal view and package work together
- Next: plan phase 2. Chapter 1 sets the pattern for all others, so its plan contains the rules for the text

---
*Phase: 01-foundation*
*Completed: 2026-12-25*

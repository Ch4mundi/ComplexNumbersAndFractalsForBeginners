#!/usr/bin/env bash
#
# Builds the package for the Windows server: a self-contained win-x64 folder, a zip of it, and DEPLOY.txt
# with the instructions for IIS. It never touches the server.
#
#   scripts/publish.sh                    test, build, check and zip
#   scripts/publish.sh --check <folder>   only check a package that already exists
#
# Runs on macOS and Linux. Result: publish/fractals-win-x64 and publish/fractals-win-x64.zip

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
NAME="fractals-win-x64"
OUT="$ROOT/publish/$NAME"
APP="FractalsForBeginners"
PATH_BASE="/Fractals"
OLDEST_RUNTIME="10.0.16" # older ones have known security holes; raise this after a .NET update

export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

fail() {
    echo "FAILED: $*" >&2
    exit 1
}

# The versions of .NET inside the package, one per line.
bundled_runtimes() {
    sed -n '/"includedFrameworks"/,/\]/s/.*"version": *"\([^"]*\)".*/\1/p' "$1/$APP.runtimeconfig.json"
}

# Reports every problem, not only the first one. Returns 1 if there is any.
check_package() {
    local folder="$1" problems=0 file version oldest
    problem() {
        echo "  - $*" >&2
        problems=$((problems + 1))
    }

    [ -d "$folder" ] || fail "there is no folder $folder"

    for file in "$APP.exe" "$APP.dll" aspnetcorev2_inprocess.dll web.config appsettings.json \
                "$APP.runtimeconfig.json" "$APP.staticwebassets.endpoints.json"; do
        [ -f "$folder/$file" ] || problem "$file is missing"
    done

    grep -qs 'hostingModel="inprocess"' "$folder/web.config" || problem "web.config does not say hostingModel=\"inprocess\""
    grep -qsF "processPath=\".\\$APP.exe\"" "$folder/web.config" || problem "web.config does not start $APP.exe"
    grep -qsE "\"PathBase\": *\"$PATH_BASE\"" "$folder/appsettings.json" || problem "PathBase in appsettings.json is not \"$PATH_BASE\""

    # The Development settings would switch the base path off on the server.
    [ ! -e "$folder/appsettings.Development.json" ] || problem "appsettings.Development.json must not be in the package"
    while IFS= read -r file; do
        problem "debug symbols must not be in the package: ${file#"$folder"/}"
    done < <(find "$folder" -name '*.pdb')

    if [ -f "$folder/$APP.runtimeconfig.json" ]; then
        [ -n "$(bundled_runtimes "$folder")" ] || problem "the package does not contain its own .NET runtime"
        while IFS= read -r version; do
            oldest="$(printf '%s\n%s\n' "$OLDEST_RUNTIME" "$version" | sort -V | head -n 1)"
            [ "$oldest" = "$OLDEST_RUNTIME" ] || problem "the .NET runtime $version is older than $OLDEST_RUNTIME; update the SDK in ~/.dotnet"
        done < <(bundled_runtimes "$folder")
    fi

    # What the browser loads. Without the .br files every visitor would download several times as much.
    local framework="$folder/wwwroot/_framework"
    [ -n "$(find "$framework" -name 'icudt_EFIGS*.dat' 2>/dev/null)" ] || problem "the culture data for German number formats is missing"
    [ -n "$(find "$framework" -name '*.wasm' 2>/dev/null)" ] || problem "there are no .wasm files"
    while IFS= read -r file; do
        [ -f "$file.br" ] || problem "not compressed: ${file#"$folder"/}"
    done < <(find "$framework" -name '*.wasm' 2>/dev/null)

    [ "$problems" -eq 0 ]
}

if [ "${1:-}" = "--check" ]; then
    [ -n "${2:-}" ] || fail "usage: publish.sh --check <folder>"
    check_package "$2" || fail "the package $2 is not fit for the server"
    echo "OK: $2"
    exit 0
fi
[ $# -eq 0 ] || fail "unknown option $1"

cd "$ROOT"
[ -x "$HOME/.dotnet/dotnet" ] || fail "there is no .NET SDK in ~/.dotnet"
dotnet --version > /dev/null || fail "the SDK that global.json asks for is not in ~/.dotnet"

# The self-check page shows the commit, so the package must be exactly that commit.
[ -z "$(git status --porcelain -- src Directory.Build.props global.json)" ] ||
    fail "there are changes that are not committed. Commit them first, because the app shows its commit."

echo "== Tests"
dotnet test --nologo -v quiet

# Always from scratch: old build files can carry CSS that no longer matches the components.
echo "== Clean build and publish"
for project in Fractals.Core Fractals.Web Fractals.Web.Client; do
    rm -rf "$ROOT/src/$project/bin" "$ROOT/src/$project/obj"
done
rm -rf "$OUT" "$OUT.zip"
dotnet publish src/Fractals.Web/Fractals.Web.csproj --nologo -v quiet \
    -c Release -r win-x64 --self-contained true -o "$OUT" \
    -p:DebugType=none -p:DebugSymbols=false

echo "== Check the package"
if ! check_package "$OUT"; then
    rm -rf "$OUT" # nobody should copy it to the server by mistake
    fail "the package had the problems above and was deleted"
fi

VERSION="$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' Directory.Build.props)"
COMMIT="$(git rev-parse --short=7 HEAD)"
RUNTIME="$(bundled_runtimes "$OUT" | sort -u | tr '\n' ' ' | sed 's/ $//')"
sed -e "s/{{VERSION}}/$VERSION/g" -e "s/{{COMMIT}}/$COMMIT/g" -e "s/{{DATE}}/$(date +%Y-%m-%d)/g" \
    -e "s/{{RUNTIME}}/$RUNTIME/g" scripts/DEPLOY.template.txt > "$OUT/DEPLOY.txt"
! grep -q '{{' "$OUT/DEPLOY.txt" || fail "DEPLOY.txt still contains a placeholder"

(cd "$ROOT/publish" && zip -qrX "$NAME.zip" "$NAME" -x '*.DS_Store')

echo "== Done"
echo "Version  $VERSION ($COMMIT), .NET $RUNTIME"
echo "Folder   $OUT ($(du -sh "$OUT" | cut -f1 | tr -d ' '))"
echo "Zip      $OUT.zip ($(du -h "$OUT.zip" | cut -f1 | tr -d ' '))"
echo "Next     follow DEPLOY.txt in that folder"

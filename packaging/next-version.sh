#!/usr/bin/env bash
# Decides the release version and whether to publish. Prints `version=x.y.z` and `publish=true|false`
# for $GITHUB_OUTPUT. Needs full history with tags (actions/checkout fetch-depth: 0).
#
#   push of a v* tag   -> that version, publish
#   push to main       -> last v* tag bumped by the merged PR's labels, publish
#                         release:major -> major, release:minor or enhancement -> minor, skip-release -> no release,
#                         otherwise conventional commits since the last tag (feat! / BREAKING CHANGE -> major,
#                         feat: -> minor), otherwise patch. A higher <Version> in Directory.Build.props wins,
#                         so editing it is the manual override for any jump.
#   anything else      -> the version a release would get, build only
set -euo pipefail

ref="${GITHUB_REF:-}"; event="${GITHUB_EVENT_NAME:-}"; sha="${GITHUB_SHA:-$(git rev-parse HEAD)}"

semver_max() { printf '%s\n' "$@" | sort -V | tail -1; }

if [[ "$ref" =~ ^refs/tags/v([0-9]+\.[0-9]+\.[0-9]+)$ ]]; then
  echo "version=${BASH_REMATCH[1]}"; echo "publish=true"; exit 0
fi

last_tag=$(git tag --list 'v[0-9]*.[0-9]*.[0-9]*' --sort=-v:refname | head -1)
last=${last_tag#v}; last=${last:-0.0.0}
props=$(grep -oP '(?<=<Version>)[0-9]+\.[0-9]+\.[0-9]+(?=</Version>)' Directory.Build.props | head -1 || true)

labels=""
if [[ "$event" == "push" && -n "${GH_TOKEN:-}" ]]; then
  labels=$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" --jq '[.[].labels[].name] | join(",")' 2>/dev/null || true)
fi
has_label() { [[ ",$labels," == *",$1,"* ]]; }

range="${last_tag:+$last_tag..}$sha"
subjects=$(git log --format='%s%n%b' "$range" 2>/dev/null || true)

if   has_label release:major; then bump=major
elif has_label release:minor || has_label enhancement; then bump=minor
elif grep -qE '^[a-z]+(\([^)]*\))?!:|^BREAKING[ -]CHANGE' <<<"$subjects"; then bump=major
elif grep -qE '^feat(\([^)]*\))?:' <<<"$subjects"; then bump=minor
else bump=patch
fi

IFS=. read -r ma mi pa <<<"$last"
case $bump in
  major) next="$((ma + 1)).0.0" ;;
  minor) next="$ma.$((mi + 1)).0" ;;
  patch) next="$ma.$mi.$((pa + 1))" ;;
esac
[[ -n "$props" ]] && next=$(semver_max "$next" "$props")

publish=false
if [[ "$event" == "push" && "$ref" == "refs/heads/main" ]]; then
  publish=true
  if has_label skip-release; then publish=false; echo "skip-release label: building only" >&2; fi
  if git tag --points-at "$sha" | grep -q '^v'; then publish=false; echo "commit is already released" >&2; fi
fi

echo "last tag ${last_tag:-none}, bump $bump, labels [${labels}] -> $next (publish=$publish)" >&2
echo "version=$next"; echo "publish=$publish"

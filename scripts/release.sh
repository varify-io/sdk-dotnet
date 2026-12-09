#!/usr/bin/env bash
# Releases every package whose folder changed since its last tag: bumps the version in its .csproj,
# writes its changelog, tags, creates a GitHub release and packs it into .tools/release/packages
# for the publish job.
#
# DRY_RUN=1 commits and tags locally, then prints what it would push instead of pushing.
set -euo pipefail

PACKAGES='Varify Varify.AspNetCore'
DRY_RUN=${DRY_RUN:-0}

cliff() {
    package=$1
    shift
    GIT_CLIFF__BUMP__INITIAL_TAG="$package@0.1.0" git-cliff \
        --include-path "src/$package/**" \
        --tag-pattern "^${package//./\\.}@" "$@"
}

set_version() {
    project=src/$1/$1.csproj
    sed "s|<Version>[^<]*</Version>|<Version>$2</Version>|" "$project" > "$project.tmp"
    mv "$project.tmp" "$project"
    grep -q "<Version>$2</Version>" "$project" || { echo "could not set the version in $project" >&2; exit 1; }
}

# A run that pushed its tags but failed before creating their GitHub releases left versions that
# never reached the publish job, and nothing counts as unreleased afterwards.
catch_up() {
    for package in $PACKAGES; do
        tag=$(git describe --tags --abbrev=0 --match "$package@*" 2>/dev/null) || continue
        if gh release view "$tag" > /dev/null 2>&1; then
            continue
        fi

        echo "$tag: catching up on its GitHub release"
        cliff "$package" --latest --strip all > ".tools/release/$package.md"
        git worktree add --quiet --detach ".tools/release/$tag" "$tag"
        dotnet pack ".tools/release/$tag/src/$package/$package.csproj" -c Release -o .tools/release/packages
        git worktree remove --force ".tools/release/$tag"
        gh release create "$tag" --verify-tag --title "$tag" --notes-file ".tools/release/$package.md"
    done
}

rm -rf .tools/release
mkdir -p .tools/release/packages
[ "$DRY_RUN" = 1 ] || catch_up
tags=''

for package in $PACKAGES; do
    unreleased=$(cliff "$package" --unreleased --context | jq '[.[].commits[]] | length')
    if [ "$unreleased" -eq 0 ]; then
        echo "$package: nothing to release"
        continue
    fi

    next=$(cliff "$package" --bumped-version)
    version=${next##*@}
    tag="$package@$version"
    set_version "$package" "$version"
    cliff "$package" --unreleased --tag "$tag" --strip all > ".tools/release/$package.md"
    cliff "$package" --tag "$tag" --output "src/$package/CHANGELOG.md"
    tags="$tags $tag"
    echo "$tag"
done

[ -n "$tags" ] || exit 0

git add src/*/CHANGELOG.md src/*/*.csproj
git commit --quiet --message 'chore(release): publish [skip ci]'
for tag in $tags; do
    git tag "$tag"
done

# Packed from the release commit, so a package's dependency on Varify names the version released with it.
for tag in $tags; do
    dotnet pack "src/${tag%@*}/${tag%@*}.csproj" -c Release -o .tools/release/packages
done

if [ "$DRY_RUN" = 1 ]; then
    echo "dry run: would push HEAD to main with:$tags"
    for tag in $tags; do
        printf 'dry run: would create GitHub release %s:\n%s\n' "$tag" "$(cat ".tools/release/${tag%@*}.md")"
    done
    exit 0
fi

# shellcheck disable=SC2086
git push --atomic origin HEAD:main $tags
for tag in $tags; do
    gh release create "$tag" --verify-tag --title "$tag" --notes-file ".tools/release/${tag%@*}.md"
done

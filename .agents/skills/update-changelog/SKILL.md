---
name: update-changelog
description: Update NetWorthTracker's CHANGELOG.md with missing customer-facing changes committed on the current branch. Use for branch changelog updates or when asked to capture unreleased changes.
---

# Update the changelog

1. Read the root `CHANGELOG.md` and identify the current branch. Use the base branch named by the user or identified by the pull request, if known. Otherwise use the locally available default branch (`origin/HEAD`, then `origin/main` or `main`). Use `git merge-base <base> HEAD` to find the branch point. If the comparison base cannot be established, ask for it before editing.
2. Review committed changes with `git diff <merge-base> HEAD`. Use `git log <merge-base>..HEAD` for context when needed. Base entries on the net changes present in `HEAD`. Exclude staged, unstaged, untracked, and reverted changes.
3. Capture changes customers can see or experience, such as new capabilities, changes to existing workflows, and fixes with an observable effect. Skip internal refactors, tests, CI, tooling, and dependency updates unless they have a concrete customer-facing effect. Describe what a customer can do or what now behaves differently. Combine related changes when they describe the same outcome.
4. Compare candidates with the existing changelog, including `Unreleased` and relevant released entries. Match by behavior and scope even when the wording differs. Follow [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/). Add missing entries under `## [Unreleased]` above the released versions. Group them under the applicable level-three headings: `Added` for new features, `Changed` for updates to existing behavior, `Deprecated` for features slated for removal, `Removed` for features already removed, `Fixed` for bug fixes, and `Security` for vulnerability fixes. Reuse existing headings, create headings only when adding an entry, and follow the file's bullet style. Preserve existing entries and release sections.
5. Review the resulting changelog diff for accuracy, duplicate entries, and unrelated edits. If every customer-facing change is already covered or the branch has none, leave the file untouched and say why.

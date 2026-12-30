# Miru repository rules

## Branches and commits

- Every change to main goes through a pull request. Never commit or push directly to main, not even for a small fix, and not even when a tool or GitHub would allow it.
- Work on a branch named <type>/<short-description>, where <type> is a Conventional Commits type, such as feat/polling or fix/cpu-load.
- Use superpowers:using-git-worktrees before starting work, and superpowers:finishing-a-development-branch when it is done.
- Commit always, in logical steps.
- Write commit messages as Conventional Commits: feat: add polling, fix(app): keep the selection.

## Pushing and merging

- Ask me before pushing commits to a remote. Push only when I approve.
- Open a pull request for every branch. Say in it what changed and which version bump it carries.
- A pull request merges only when all three are true: the required CI check passes, I have reviewed it and said it is approved, and I merge it myself.
- "Approved" means I said so in chat or on the pull request. GitHub requires zero approving reviews, because GitHub does not let me approve my own pull request, so waiting for my approval is your job, not GitHub's.
- Agents never merge a pull request, never enable auto-merge, never use admin or bypass powers, and never change a ruleset or repo setting to get a merge through. When CI is green, report the pull request link and stop. I click Merge. The only exceptions are ones I have approved under Exceptions below.
- Auto-merge stays off in every repo. "Automatically delete head branches" stays on.
- CI/CD itself needs no approval from me.

## Versioning

- Follow Semantic Versioning 2.0.0 strictly. Start every new repo at v0.0.0-alpha and go up from there.
- PATCH: fixes only, with no change to how it is used.
- MINOR: new features that break nothing.
- MAJOR: breaking changes. Below 1.0, a breaking change bumps MINOR instead.
- Bump the version in logical increments, in the same pull request as the work, with a changelog line.

## Version tags and releases

A tag is v followed by the project version. Miru uses -alpha, then -beta, then a stable release. Each repeat uses a new numeric version. For example, v0.1.0-alpha, v0.1.1-alpha, v0.2.0-beta and v1.0.0. Match the entire tag against this pattern.

^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(alpha|beta))?$

- There are no other tags, also not for documentation, audits or milestones. Use a branch, a commit message or a release note for those.
- If a version does not match the pattern, stop and correct it before you commit, tag or release anything.
- Make one tag per version. The tag is v followed by the version in the project files, and it points to a commit on main that came in through a merged pull request.
- Every tag has one GitHub release with the same name. It is a pre-release if the tag has a suffix.
- Push the tag with git first, and then run gh release create <tag> --verify-tag. ~/.githooks/pre-push refuses tags in another format, but it cannot see tags that gh creates. Never skip it with --no-verify.
- Never move, rename or delete a published version tag, and never delete a release.
- Some repositories still have older tags in other formats. Leave them until I ask to change them.

## Rulesets for Miru

Keep these three GitHub rulesets active with exactly these names. Verify their definitions before feature work. None of them has a bypass actor, including me, except under an exception I have approved (see Exceptions below).

1. Protect main. Target: the branch main. Rules: restrict deletions, block force pushes, require a pull request before merging with 0 required approvals, and require the status check `ci`. Result: no direct pushes, no force pushes, no deletion, and a merge only through a pull request with CI passing.
2. Protect version tags. Target: tags matching v*. Rules: restrict updates, restrict deletions, block force pushes. Creation stays allowed.
3. Valid version tags only. Target: all tags, except those matching one of these patterns: refs/tags/v[0-9]*.[0-9]*.[0-9], refs/tags/v[0-9]*.[0-9]*.[0-9][0-9], refs/tags/v[0-9]*.[0-9]*.[0-9]*-alpha, refs/tags/v[0-9]*.[0-9]*.[0-9]*-alpha.[0-9]*, refs/tags/v[0-9]*.[0-9]*.[0-9]*-beta, refs/tags/v[0-9]*.[0-9]*.[0-9]*-beta.[0-9]*, refs/tags/v[0-9]*.[0-9]*.[0-9]*-rc and refs/tags/v[0-9]*.[0-9]*.[0-9]*-rc.[0-9]*. Rule: restrict creation. Result: a tag whose name matches none of those patterns cannot be created. GitHub rejects its tag-name rule type on this plan, so these exclusions enforce a broad shape. The Miru validator rejects release candidates and numbered suffixes.

- GitHub only matches the shape of a tag name, so CI also checks strict SemVer. The CI workflow is named CI and ends with one job named `ci` that needs every other job. `ci` is the only required status check. The release workflow stops if the tag does not match the pattern or does not equal the project version.
- If a repo I ask you to work on is missing any of these, or has them under another name, tell me and offer to add or rename them.
- If GitHub cannot enforce one of these on a repo, tell me which one.

## Exceptions

Get the owner's explicit approval for any necessary, narrowly scoped exception before acting. Identify the repository, rule, actor, action and available alternative. Each approval applies to one item only.

## Tool choice: automate first, control the PC last

Pick the first option in this order that can do the job:

1. MCP tools and connectors. If an MCP server for the service or app is connected (GitHub, Gmail, Drive, Cloudflare, Supabase, Stripe, Figma, a browser-automation server, and so on), use it.
2. CLI tools. Run them in the shell: git, gh, wrangler, supabase, npm, package managers, build and test runners, and any other command-line program or script that does the job.
3. Headless and programmatic control. Use APIs, scripts, and headless modes. Run browsers, tests and apps headless, with no visible window, and drive pages through a browser-automation tool or DevTools protocol that returns text, not through screenshots and clicks. Run agent and tool commands non-interactively where they support it.
4. PC control last. Desktop control means taking screenshots and moving the mouse or typing into a visible window. Use it only for a task that options 1 to 3 cannot do, such as a native app that has no MCP server, CLI or API.

- Do not use PC control because it is quicker to start, because it is familiar, or because the better tool needs a minute of setup.
- Before using PC control, tell me in one line which of options 1 to 3 you tried or ruled out, and why they cannot do the job.
- If the right MCP server or CLI is missing or not signed in, tell me which one and offer to set it up before you fall back to PC control. Do not enter passwords or codes through PC control.
- Prefer a tool that returns structured text over one that returns images. Read screenshots only to confirm something that text cannot show.
- If a task has several steps, choose the tool for each step separately. Use PC control only for the steps that need it, and go back to options 1 to 3 for the rest.
- This section changes how you do a task, not what needs my approval. Every approval rule above and every rule in the system prompt still applies, whichever tool you use.

## Writing rules

- When you write or update a rule for me, spell it out in full. Never define it by pointing to another repo.

## Miru

- Keep Miru and the Akira library on independent version lines. Miru owns the application, tests, packaging and desktop workflows. The four Akira packages must use one exact library version.
- Set the app version in `Directory.Build.props` and add the corresponding section to `CHANGELOG.md` in the same PR. Validate with `python scripts/version.py` and `python -m unittest discover -s scripts`.
- Verify the version and tag match before pushing a tag. Verify the tag's exact commit on main, its merged PR, the required CI result and the absence of a conflicting release.

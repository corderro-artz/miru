# Miru repository rules

## Branches and commits

- Commit small inline fixes straight to main, including fixes made by agents. Pushing them still needs my approval.
- For larger tasks and feature sets, work on a branch named <type>/<short-description>, where <type> is a Conventional Commits type, such as feat/polling or fix/cpu-load, and merge it into main through a pull request.
- Use superpowers:using-git-worktrees before starting work, and superpowers:finishing-a-development-branch when it is done.
- Commit always, in logical steps.
- Write commit messages as Conventional Commits: feat: add polling, fix(app): keep the selection.

## Pushing and merging

- Ask me before pushing commits to a remote. Push only when I approve.
- Open a pull request for every branch. Say in it what changed and which version bump it carries.
- A pull request merges only when all three are true: the required CI check passes, I have reviewed it and said it is approved, and I merge it myself.
- "Approved" means I said so in chat or on the pull request. GitHub requires zero approving reviews, because GitHub does not let me approve my own pull request, so waiting for my approval is your job, not GitHub's.
- Agents never merge a pull request, never enable auto-merge, and never change a ruleset or repo setting to get a merge through. They use the admin bypass for one thing only: pushing a small inline fix to main after I approved that push. When CI is green, report the pull request link and stop. I click Merge. The only exceptions are ones I have approved under Exceptions below.
- Auto-merge stays off in every repo. "Automatically delete head branches" stays on.
- CI/CD itself needs no approval from me.

## Versioning

- Follow Semantic Versioning 2.0.0 strictly. Start every new repo at v0.0.0-alpha and go up from there.
- PATCH: fixes only, with no change to how it is used.
- MINOR: new features that break nothing.
- MAJOR: breaking changes. Below 1.0, a breaking change bumps MINOR instead.
- Bump the version in logical increments, in the same commit or pull request as the work, with a changelog line.

## Version tags and releases

A tag is v followed by the project version. Miru uses -alpha, then -beta, then a stable release. Each repeat uses a new numeric version. For example, v0.1.0-alpha, v0.1.1-alpha, v0.2.0-beta and v1.0.0. Match the entire tag against this pattern.

^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(alpha|beta))?$

- There are no other tags, also not for documentation, audits or milestones. Use a branch, a commit message or a release note for those.
- If a version does not match the pattern, stop and correct it before you commit, tag or release anything.
- Make one tag per version. The tag is v followed by the version in the project files, and it points to a commit on main that came in through a merged pull request.
- Every tag has one GitHub release with the same name. It is a pre-release if the tag has a suffix.
- Push the tag with git first, and then run gh release create <tag> --verify-tag. ~/.githooks/pre-push refuses tags in another format, but it cannot see tags that gh creates. Never skip it with --no-verify.
- Never move, rename or delete a published version tag. Delete a release only when I ask for it.
- Some repositories still have older tags in other formats. Leave them until I ask to change them.

## Rulesets on every remote repo

Create all four as active GitHub rulesets, with exactly these names, when you create a new repo and before any feature work. Then read them back and compare their full contents with the text below, not only their names. Every existing public Vaporsoft repo has them too.

1. `main: no force push or delete`. Target: the default branch. Rules: restrict deletions, block force pushes. No bypass, not even for me.
2. `main: pull request with CI`. Target: the default branch. Rules: require a pull request before merging, with 0 required approvals, and require the status check `ci` from GitHub Actions. Bypass: the repository admin role, always, so that small inline fixes can go straight to main. In a repo whose own workflow has to push to main, also the deploy key, always, and nothing else.
3. `Protect version tags`. Target: tags matching `refs/tags/v*`. Rules: restrict updates, restrict deletions, block force pushes. Creating them stays allowed. No bypass.
4. `Version tags only`. Target: all tags, except the 180 patterns described below. Rule: restrict creation. No bypass.

The 180 patterns are every combination of `refs/tags/v<major>.<minor>.<patch><suffix>`, where:

- `<major>` is `[0-9]` or `[1-9][0-9]` (0 to 99).
- `<minor>` and `<patch>` are each `[0-9]`, `[1-9][0-9]` or `[1-9][0-9][0-9]` (0 to 999).
- `<suffix>` is nothing, or `-alpha`, `-beta` or `-rc`, each alone, followed by `.[2-9]`, or followed by `.[1-9][0-9]`.

More on these four:

- Leave immutable releases off in every repo, so that a mistaken release can be fixed or removed quickly.
- GitHub only matches the shape of a tag name, so CI also checks strict SemVer. The CI workflow is named CI and ends with one job named `ci` that needs every other job. `ci` is the only required status check. The release workflow stops if the tag does not match the strict pattern or does not equal the version in the project files.
- Leave `main: pull request with CI` off a repo that has no `ci` check on pull requests. Add it once that is fixed. The other three still apply.
- GitHub does not allow the GitHub Actions app as a bypass, not in a personal account and not in an organization. A workflow that has to push to main uses a deploy key instead: one write key per repo, its private half stored only as that repo's Actions secret `MAIN_PUSH_KEY`, and loaded only in the job that pushes. A job that installs packages or runs other people's code never gets the key. A push made with the key starts workflows, so check that nothing loops or runs twice.
- Never put these rulesets on an nfty-public repo. nfty creates it and tags its releases <set>-v<number>, which `Version tags only` would block.
- If a repo I ask you to work on is missing any of these, has them under another name, or has different contents, tell me and offer to fix it.
- If GitHub cannot enforce one of these on a repo, such as a private repo on my plan, tell me which one.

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

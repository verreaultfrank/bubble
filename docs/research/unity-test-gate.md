# Research: headless Unity test gate before push

Ticket: verreaultfrank/bubble#6 (child of map #1). Project: Unity 6000.3.30f1 (`ProjectSettings/ProjectVersion.txt`), Windows, no CI.

## Answer

Use a git `pre-push` hook that runs the Unity 6.3 Editor in batchmode with `-runTests -testPlatform EditMode` against a tiny EditMode-only suite, and exits non-zero if the NUnit XML shows failures or Unity fails to start. Commit the hook under `tools/githooks/` and enable it per clone with `git config core.hooksPath tools/githooks`.

## Findings (each with its source)

### Git hook mechanics
- `pre-push` gets two args (remote name, location) and one stdin line per ref. A non-zero exit aborts the push. ([githooks](https://git-scm.com/docs/githooks))
- Hooks live in `$GIT_DIR/hooks` unless `core.hooksPath` is set. Hooks without the executable bit are ignored. ([githooks](https://git-scm.com/docs/githooks))
- `git push --no-verify` bypasses the hook completely. ([git-push](https://git-scm.com/docs/git-push)) So the gate is advisory: agents must be told not to use it.
- `.git/hooks` is not versioned. The githooks page doesn't say hooks are copied on clone, so a committed directory plus `core.hooksPath` is the way to share it. (My inference; the page is silent.)
- Deleting a ref is signalled by `(delete)` as local-ref with an all-zero object name, so the hook should skip the test run for deletions.

### Running tests from the command line
Source: [Unity Test Framework command line reference](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html) (the 1.6 URL returned 404; the 1.4 page was read, check the version your project resolves).
- `-runTests`; `-testPlatform EditMode|PlayMode|<BuildTarget>` (default EditMode); `-testResults <path>` (NUnit XML, default project root); `-testFilter`, `-testCategory`, `-assemblyNames` (semicolon-separated, `!` negation); `-testSettingsFile`; `-runSynchronously` (EditMode only, drops multi-frame tests).
- Use `-batchmode` to avoid manual input. The page says there is "no common definition for exit codes" for components under test, so do not rely on the exit code alone. Parse the XML result (`<test-run ... result="Passed|Failed" failed="N">`; XML shape is standard NUnit 3, not spelled out on that page).
- Unity docs for `-quit`: with `-runTests` it "causes the Editor to quit immediately, before in-progress tests have chance to complete". Do NOT pass `-quit`. ([Editor command line arguments, 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/editor))
- Batchmode exits with code 1 on exceptions or failed operations (e.g. compile errors). Same page.
- `-logFile <path>` writes the log; `-logFile -` sends it to the console, and on Windows it can target stdout. `-nographics` skips graphics device init (no GPU needed) but turns off logs unless `-logFile` is set. Same page.
- `-accept-apiupdate` is needed in batchmode if the API Updater must run, otherwise compile errors may result. Same page. Not needed for a clean project.
- Pass `-projectPath` (absolute or relative; quote paths with spaces).

### Single-instance constraint (Windows pain point)
"You can't open a project in batch mode while the Editor has the same project open; only a single instance of Unity can run at a time." ([6.3 command line](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/editor)). So if a developer has the Editor open on the main project, the hook cannot run there. Options: (a) hook detects the lock (e.g. `Temp/UnityLockfile`, or the Unity batch launch failing) and fails with a clear message "close the Editor", or (b) run the tests in a throwaway copy/worktree (cost: a full `Library/` import on first run, which is slow; could be mitigated by copying `Library/`). Recommendation: (a) for the minimal gate; (b) is a later optimisation. (Lockfile name is from experience, not from the docs read here: verify.)

### Licensing
- Batchmode license activation with `-serial/-username/-password` requires `-batchmode` (and `-quit` is recommended there). `-returnlicense` returns serial/named-user licences. ([6.3 command line](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/editor))
- Per Unity's licence-management manual, that command-line procedure applies to Plus/Pro serial licences, not Unity Personal; Personal is activated by signing in through Unity Hub ([Manage your license through the command line](https://docs.unity3d.com/6000.5/Documentation/Manual/ManagingYourUnityLicense.html), found via search; the 6000.5 and 6000.6 versions were not fully read).
- Practical consequence for a local-machine gate: no activation step is needed in the hook. The Editor already installed and signed in via Hub holds a valid licence, and batchmode reuses it. Do not put credentials in the hook. (Inference; not verified on this machine.)

### Keeping the suite minimal
- Only EditMode, pure-logic tests (no scenes, no Netcode spawn, no PlayMode): fastest and runnable with `-runSynchronously`.
- Put gate tests in one test assembly and run just it via `-assemblyNames`, or tag with `[Category("PrePush")]` and use `-testCategory PrePush`.
- Cap scope with a rule: a test earns a place only if it covers a pure rule (scoring, state machines, serialization); no sleeping/multiframe tests.
- Compile errors are caught for free: batchmode exits 1 if scripts do not compile, so a trivial smoke test doubles as a compile gate.
- PlayMode/Netcode integration tests belong outside the gate (run manually or on demand), because PlayMode needs a player loop and, per the docs, has its own heartbeat timeouts (`-playerHeartbeatTimeout`, default 10 min).

### Run time
Not measured: Unity docs give no numbers. Expected cost is dominated by Editor startup + script compile/domain reload, typically tens of seconds with a warm `Library/` and minutes on a cold import (my estimate, unverified). Measure once on this machine before committing to a threshold. Installed editor on this machine: `C:\Program Files\Unity\Hub\Editor\6000.3.30f1`.

## Sketch of the hook (illustrative, untested)

```sh
#!/bin/sh
# tools/githooks/pre-push
while read local_ref local_sha remote_ref remote_sha; do
  [ "$local_ref" = "(delete)" ] && exit 0
done
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Unity.exe"
RESULT="Temp/prepush-results.xml"
"$UNITY" -batchmode -nographics -projectPath "$(pwd)" \
  -runTests -testPlatform EditMode -testCategory PrePush \
  -testResults "$RESULT" -logFile Temp/prepush.log
code=$?
if [ ! -f "$RESULT" ] || grep -q 'result="Failed' "$RESULT" || [ $code -ne 0 ]; then
  echo "Unity test gate failed (exit $code). See Temp/prepush.log" >&2
  exit 1
fi
```

The editor path should come from an env var / `ProjectVersion.txt` rather than being hard-coded.

## Open items / not verified
- Actual exit code on test failure (docs say undefined): the sketch checks the XML instead.
- Run time on this machine.
- Whether `com.unity.test-framework` is already resolved in the project (it is not listed in `Packages/manifest.json`; it may need adding explicitly).
- Lockfile detection method.

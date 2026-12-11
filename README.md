# bubble

https://youtu.be/qZvoLxNQOb0

https://youtu.be/lYts0izWaXQ

https://youtu.be/P519uteI7_Y

## One-time setup

Run these once in every clone (and every worktree's main clone). Unity 6000.3.30f1 must be installed through Unity Hub.

1. **Git LFS.** Binary art and audio live in Git LFS (`.gitattributes`). Install [Git LFS](https://git-lfs.com) (Git for Windows ships it), then:

   ```sh
   git lfs install
   git lfs pull
   ```

2. **The Gate.** Turn on the committed `pre-push` hook, which runs the EditMode `PrePush` tests before every push (`docs/agents/workflow.md`, "The Gate"):

   ```sh
   git config core.hooksPath tools/githooks
   ```

   `tools/githooks/` also runs the Git LFS hooks, because `core.hooksPath` replaces `.git/hooks`. The hook looks for Unity at `C:/Program Files/Unity/Hub/Editor/<version>/Editor/Unity.exe` on Windows (`/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity` on macOS, `~/Unity/Hub/Editor/<version>/Editor/Unity` on Linux), with the version from `ProjectSettings/ProjectVersion.txt`. Set `UNITY_PATH` to override it. Close the Unity Editor before you push: batchmode can't open a project the Editor has open. Never push with `--no-verify`.

3. **Smart Merge.** `.unity`, `.prefab` and `.asset` files merge with UnityYAMLMerge. Register the merge driver (Windows, Git Bash):

   ```sh
   git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
   git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A"
   git config merge.unityyamlmerge.recursive binary
   ```

   On macOS the tool is at `/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/Tools/UnityYAMLMerge`. Update the path when the Unity version changes. Without the driver, Git falls back to its normal text merge.

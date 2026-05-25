# Visual snapshot baselines

This folder stores the approved screenshots used by the Appium device tests.

Platform folders:

- `android`
- `ios`
- `maccatalyst`
- `windows`

Workflow:

1. Build and deploy `Plugin.VariableFont.TestHost` for the target platform.
2. Run the corresponding `Plugin.VariableFont.UITests.*` project with `VF_*` environment variables configured.
3. Set `VF_APPROVE_SNAPSHOTS=true` on the first successful run or when intentionally updating the visual baseline.
4. Commit the generated `.png` files under the platform folder.

Without `VF_APPROVE_SNAPSHOTS=true`, the tests compare current screenshots against the committed baselines and fail on visible regressions beyond the configured tolerance.

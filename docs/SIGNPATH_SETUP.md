# SignPath code signing setup

Free Authenticode signing for open-source Bicuist via [SignPath Foundation](https://signpath.org). UAC will show publisher **SignPath Foundation** (not Bicuist).

## One-time (you)

1. **Public GitHub repo** — push this repository to GitHub and set visibility to **Public**.
2. **Apply** at [signpath.org](https://signpath.org) — describe the project as a Windows Update recovery tool (Bicuist / CleanupTool.exe).
3. After approval, in SignPath:
   - Create a project linked to the GitHub repo.
   - Add artifact configuration from [`.signpath/artifact-configuration.xml`](../.signpath/artifact-configuration.xml) (or import the XML).
   - Create a **release** signing policy (manual approval for first runs is fine).
   - Install the **SignPath GitHub App** on the repo.
4. **GitHub secrets** (Settings → Secrets and variables → Actions):
   - `SIGNPATH_API_TOKEN` — API token with submitter permission on the release policy.
5. **GitHub variables** (optional; or edit workflow defaults):
   - `SIGNPATH_ORGANIZATION_ID`
   - `SIGNPATH_PROJECT_SLUG`
   - `SIGNPATH_SIGNING_POLICY_SLUG`
   - `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG` (if not using project default)

## Release build (CI)

Trigger manually: **Actions → Release sign → Run workflow**, or push a tag `v*`.

The workflow:

1. Runs pre-VM tests
2. Publishes unsigned bootstrap + payload
3. Submits to SignPath and waits for signed output
4. Rebuilds `payload.zip` + `payload.version` from signed payload EXE
5. Uploads release artifacts and verifies Authenticode

Download signed files from the workflow artifacts, copy to `web/public/download/`, then:

```powershell
cd web
railway up
powershell -ExecutionPolicy Bypass -File ..\scripts\run-website-safe-test.ps1
powershell -ExecutionPolicy Bypass -File ..\scripts\verify-authenticode.ps1
```

## Local signing (paid certificate)

If you have an OV/EV cert in the Windows store:

```powershell
$env:AuthenticodeCertThumbprint = 'YOUR_SHA1_THUMBPRINT'
powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1 -Sign
```

This signs **both** `release\CleanupTool.exe` (bootstrap) and `release\payload\CleanupTool.exe` before zipping.

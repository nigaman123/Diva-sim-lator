# Diva Simulator Cloud Save Setup

The Unity project uses local-first PlayerPrefs storage and an optional Cloudflare Worker + KV cloud endpoint.

## Saved progress
- Wallet, total inventory, fame, story chapter, defeated rival count and separate water/snack/bag counts.
- Ten separate shopkeeper-affinity values (0–100).
- Local saves continue to work offline.

## Current deployment status
Cloud sync is **not live yet**. The Worker code and a manual GitHub Actions deployment workflow are prepared, but they need a Cloudflare account configuration supplied through repository Actions secrets. The Unity constant `WorkerUrl` stays blank until the deployment workflow is run successfully.

## One-time setup (GitHub mobile app/browser)
1. In Cloudflare, create a KV namespace for Diva saves. Keep the namespace ID private.
2. In the GitHub repository, open **Settings → Secrets and variables → Actions → New repository secret**. Add these four secrets:
   - `CLOUDFLARE_API_TOKEN`: a Cloudflare API token with permission to deploy Workers and manage the selected KV namespace.
   - `CLOUDFLARE_ACCOUNT_ID`: the Cloudflare account ID.
   - `CLOUDFLARE_KV_NAMESPACE_ID`: the 32-character KV namespace ID.
   - `DIVA_WORKER_URL`: the deployed Worker HTTPS endpoint ending exactly in `/save` (for example, `https://your-worker.your-subdomain.workers.dev/save`).
3. Open **Actions → Deploy Diva cloud save → Run workflow**.
4. Confirm the workflow succeeds. It deploys the Worker, replaces the KV placeholder, and commits the HTTPS endpoint into `DivaCloudSave.cs`.
5. Rebuild the Unity Android app so the non-empty Worker URL is included, then test save/load on a real device with internet access.

Never paste Cloudflare API tokens or account secrets into a chat, issue, or public repository file. A trusted adult can help with the Cloudflare account and secret setup.

## Automated checks
Run `npm test` from this directory. GitHub Actions runs the Worker syntax check and tests whenever `cloud-save/**` changes. These tests validate the Worker in a simulated KV environment; they do not prove that the user's Cloudflare account is deployed.

## Limitations
- A Cloudflare account, real KV namespace and HTTPS Worker deployment are required; this GitHub connection cannot create those resources inside the user's Cloudflare account.
- The UUID is a save-key identifier, not a full login/authentication system or competitive-game anti-cheat.
- The new deploy workflow requires the four repository secrets above and must be manually started once.
- The local save remains the fallback when cloud access is unavailable.

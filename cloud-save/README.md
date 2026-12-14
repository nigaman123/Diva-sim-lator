# Diva Simulator Cloud Save Setup

The Unity project uses local-first PlayerPrefs storage and an optional Cloudflare Worker + KV cloud endpoint.

## Saved progress
- Wallet, total inventory, fame, story chapter, defeated-rival count and separate water/snack/bag counts.
- Ten separate shopkeeper-affinity values (0–100) and the neighbourhood debt balance.
- Local saves continue to work offline.

## Current deployment status
Cloud sync is **not live yet**. The Worker and a manual GitHub Actions deployment workflow are prepared. The workflow can create/reuse the KV namespace, read the account's workers.dev subdomain, deploy the Worker and write the resulting save URL into the Unity source. It needs a Cloudflare account token and account ID.

## One-time setup (GitHub mobile app/browser)
1. In Cloudflare, create an API token with permission to manage Workers Scripts and Workers KV namespaces, and permission to read the account's workers.dev subdomain.
2. In the GitHub repository, open **Settings → Secrets and variables → Actions → New repository secret**. Add:
   - `CLOUDFLARE_API_TOKEN`: your Cloudflare API token.
   - `CLOUDFLARE_ACCOUNT_ID`: your Cloudflare account ID.
3. In Cloudflare Workers & Pages, make sure a `workers.dev` subdomain is enabled for the account.
4. Open **Actions → Deploy Diva cloud save → Run workflow**.
5. Confirm the workflow succeeds. It creates or reuses the `diva-simulator-save` KV namespace, deploys the Worker, and commits the actual HTTPS endpoint into `DivaCloudSave.cs`.
6. Rebuild the Unity Android app so the non-empty Worker URL is included, then test save/load on a real device with internet access.

Never paste Cloudflare API tokens or account secrets into a chat, issue, or public repository file. Have a trusted adult help manage the Cloudflare account and GitHub repository secrets.

## Automated checks
Run `npm test` from this directory. GitHub Actions runs the Worker syntax check and tests whenever `cloud-save/**` changes. These tests use a simulated KV namespace; they do not by themselves prove that a real Cloudflare account is deployed.

## Limitations
- A Cloudflare account, API token and enabled workers.dev subdomain are required. This GitHub connection cannot create or access resources inside the user's Cloudflare account without those credentials.
- The UUID is a save-key identifier, not a full login/authentication system or competitive-game anti-cheat.
- Storekeeper relationship gains are intentionally slow: the first conversation gives no affinity; after that, at most +1 is awarded every five minutes per shop, and +2 for completing that shop's job. Conversation cooldown timestamps are stored locally on the device.
- The deploy workflow must be manually started once and its success confirmed.
- The local save remains the fallback when cloud access is unavailable.

# Diva Simulator Cloud Save Setup

The Unity project now contains a local-first save adapter and a Cloudflare Worker API.

## Current behavior
- Money, total inventory, fame, story chapter, defeated-rival progress and separate water/snack/bag counts and ten individual shopkeeper-affinity levels are saved immediately to Android/Unity PlayerPrefs.
- The game continues to work offline using the local save.
- Cloud synchronization is **not active yet**. The Unity constant `WorkerUrl` in `UnityProject/Assets/Scripts/DivaCloudSave.cs` is intentionally blank until the Worker is deployed and its real HTTPS URL is configured. The ten shopkeeper relationship values are saved with the rest of the progress.
- The Worker stores money, total inventory, fame, story chapter, defeated-rival progress and separate water/snack/bag counts in one record per randomly generated player UUID in Cloudflare KV.
- Run the local Worker tests with `npm test` from this directory. GitHub Actions runs these tests automatically when `cloud-save/**` changes.

## Deploy the Worker
1. Create a Cloudflare KV namespace for Diva saves.
2. Replace `REPLACE_WITH_CLOUDFLARE_KV_NAMESPACE_ID` in `wrangler.toml` with that namespace ID.
3. From the `cloud-save` directory, deploy with Wrangler using the Cloudflare account you control.
4. Copy the deployed Worker HTTPS URL and append `/save`.
5. Set that exact URL as `WorkerUrl` in `DivaCloudSave.cs`, then commit and rebuild the Unity Android app.

## Important limitations
- A Cloudflare account and KV namespace are required; neither can be created from this GitHub connection. The repository still has a placeholder KV namespace ID and the Unity `WorkerUrl` remains blank, so live cloud sync is not enabled.
- The UUID acts as an unguessable save key, not a full account/login system. Do not treat this as secure account authentication or competitive-game anti-cheat.
- Cloud sync must be tested on a real Android device with network access before claiming it works.
- The local save is the fallback if the cloud is unavailable.

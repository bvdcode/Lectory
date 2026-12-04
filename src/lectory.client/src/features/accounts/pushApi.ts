import { fetchApi } from "../../shared/apiRequest";
import { changeAccount } from "./accountsApi";

type PushConfig = { publicKey: string; endpoint: string | null };

export async function readPushConfig(
  signal?: AbortSignal,
): Promise<PushConfig> {
  const response = await fetchApi("/api/push", { signal });
  return response.json();
}

export function registerPushDevice(
  token: string,
  subscription: PushSubscription,
  signal?: AbortSignal,
) {
  const keys = subscription.toJSON().keys;
  if (!keys?.auth || !keys.p256dh) {
    throw new Error("Missing browser subscription keys");
  }
  return changeAccount(
    "/api/push",
    token,
    "PUT",
    {
      endpoint: subscription.endpoint,
      publicKey: keys.p256dh,
      authSecret: keys.auth,
    },
    signal,
  );
}

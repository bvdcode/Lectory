/// <reference lib="webworker" />
import {
  cleanupOutdatedCaches,
  createHandlerBoundToURL,
  precacheAndRoute,
  type PrecacheEntry,
} from "workbox-precaching";
import { NavigationRoute, registerRoute } from "workbox-routing";
import {
  readPushConfig,
  registerPushDevice,
} from "./features/accounts/pushApi";
import { readSession, changeAccount } from "./features/accounts/accountsApi";
import { pushNotification } from "./shared/i18n/pushNotification";

declare const self: ServiceWorkerGlobalScope & {
  __WB_MANIFEST: PrecacheEntry[];
};

precacheAndRoute(self.__WB_MANIFEST);
cleanupOutdatedCaches();
registerRoute(
  new NavigationRoute(createHandlerBoundToURL("index.html"), {
    allowlist: [
      /^\/(?:library(?:\/(?:categories|lessons)\/[^/?]+)?\/?|profile\/?|admin\/?)?(?:\?|$)/,
    ],
  }),
);
self.addEventListener("message", (event) => {
  if (event.data?.type === "SKIP_WAITING") {
    event.waitUntil(self.skipWaiting());
  }
});
self.addEventListener("push", (event) => {
  const data = event.data?.json();
  if (data && typeof data === "object") {
    const notification = pushNotification(data);
    if (notification) {
      event.waitUntil(
        self.registration.showNotification(
          notification.title,
          notification.options,
        ),
      );
    }
  }
});
self.addEventListener("pushsubscriptionchange", (event) => {
  event.waitUntil(renewSubscription(event));
});

async function renewSubscription(event: PushSubscriptionChangeEvent) {
  if (!event.oldSubscription) {
    return;
  }
  const session = await readSession();
  if (!session.user) {
    return;
  }
  const config = await readPushConfig();
  if (config.endpoint !== event.oldSubscription.endpoint) {
    return;
  }
  if (event.newSubscription) {
    await registerPushDevice(session.requestToken, event.newSubscription);
  } else {
    await changeAccount("/api/push", session.requestToken, "DELETE");
  }
}

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  event.waitUntil(openNotification("/profile"));
});

async function openNotification(path: string) {
  const url = new URL(path, self.location.origin).href;
  const windows = await self.clients.matchAll({ type: "window" });
  const current = windows.find((client) => client.url === url);
  if (current) {
    await current.focus();
  } else {
    await self.clients.openWindow(url);
  }
}

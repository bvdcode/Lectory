const activationTimeout = 30_000;

export async function applyAppUpdate(activate: () => Promise<void>) {
  const registration = await navigator.serviceWorker.getRegistration();
  const waiting = registration?.waiting;
  const worker = waiting ?? registration?.active;
  if (
    !worker ||
    !(await waitForActivation(worker, waiting ? activate : undefined))
  ) {
    return false;
  }
  window.location.reload();
  return true;
}

function waitForActivation(
  worker: ServiceWorker,
  activate?: () => Promise<void>,
) {
  return new Promise<boolean>((resolve) => {
    const timer = setTimeout(() => finish(false), activationTimeout);
    function finish(activated: boolean) {
      clearTimeout(timer);
      worker.removeEventListener("statechange", checkState);
      resolve(activated);
    }
    function checkState() {
      if (worker.state === "activated" || worker.state === "redundant") {
        finish(worker.state === "activated");
      }
    }
    worker.addEventListener("statechange", checkState);
    checkState();
    if (worker.state === "installed") {
      void activate?.().catch(() => finish(false));
    }
  });
}

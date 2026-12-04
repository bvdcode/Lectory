import { createInstance } from "i18next";
import {
  isLanguagePreference,
  languages,
  resolveLanguage,
} from "./languagePreference";
import type en from "./locales/en.json";

const messages = import.meta.glob<typeof en.notification>("./locales/*.json", {
  eager: true,
  import: "notification",
});
const translator = createInstance();
void translator.init({
  initAsync: false,
  fallbackLng: "en",
  resources: Object.fromEntries(
    languages.map((language) => [
      language,
      { translation: messages[`./locales/${language}.json`] },
    ]),
  ),
  interpolation: { escapeValue: false },
});

export function pushNotification(payload: object) {
  if (
    !("type" in payload) ||
    !("language" in payload) ||
    typeof payload.language !== "string" ||
    !isLanguagePreference(payload.language)
  ) {
    return null;
  }
  const language = resolveLanguage(payload.language);
  const t = translator.getFixedT(language);
  const options = {
    lang: language,
    icon: "/icons/lectory-192.png",
    badge: "/icons/lectory-badge-96.png",
  };
  switch (payload.type) {
    case "signIn": {
      if (
        !("occurredAt" in payload) ||
        typeof payload.occurredAt !== "string"
      ) {
        return null;
      }
      const time = Date.parse(payload.occurredAt);
      if (!Number.isFinite(time)) {
        return null;
      }
      const date = new Intl.DateTimeFormat(language, {
        dateStyle: "short",
        timeStyle: "short",
      }).format(time);
      return {
        title: t("signInTitle"),
        options: {
          ...options,
          body: t("signInBody", { date }),
          tag: "sign-in",
        },
      };
    }
    default:
      return null;
  }
}

import i18n from "i18next";
import { addTranslation } from "media-chrome/dist/utils/i18n.js";
import { initReactI18next } from "react-i18next";
import type en from "./locales/en.json";
import {
  languages,
  readLanguagePreference,
  resolveLanguage,
} from "./languagePreference";

const dictionaries = import.meta.glob<typeof en>("./locales/*.json", {
  eager: true,
  import: "default",
});
const resources = Object.fromEntries(
  languages.map((language) => [
    language,
    {
      translation: dictionaries[`./locales/${language}.json`],
    },
  ]),
);

for (const language of languages) {
  const {
    library,
    study: { player },
  } = dictionaries[`./locales/${language}.json`];
  addTranslation(language, {
    Play: player.play,
    play: player.play,
    Pause: player.pause,
    pause: player.pause,
    Mute: player.mute,
    mute: player.mute,
    Unmute: player.unmute,
    unmute: player.unmute,
    Captions: library.subtitles.title,
    "closed captions": library.subtitles.title,
    Off: library.subtitles.off,
    "Playback rate": player.speed,
    "Playback rate {playbackRate}": player.speedValue,
    "Enter fullscreen mode": player.fullscreen,
    "enter fullscreen mode": player.fullscreen,
    "Exit fullscreen mode": player.exitFullscreen,
    "exit fullscreen mode": player.exitFullscreen,
    "Enter picture in picture mode": player.pip,
    "enter picture in picture mode": player.pip,
    "Exit picture in picture mode": player.exitPip,
    "exit picture in picture mode": player.exitPip,
    volume: player.volume,
    seek: player.seek,
    "playback time": player.time,
    "video player": player.title,
  });
}

await i18n.use(initReactI18next).init({
  lng: resolveLanguage(readLanguagePreference()),
  fallbackLng: "en",
  supportedLngs: [...languages],
  resources,
  interpolation: { escapeValue: false },
});

window.addEventListener("languagechange", () => {
  if (readLanguagePreference() === "auto") {
    void i18n.changeLanguage(resolveLanguage("auto"));
  }
});

export default i18n;

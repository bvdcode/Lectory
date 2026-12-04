export type CourseCoverEdit =
  | { kind: "keep" }
  | { kind: "replace"; file: File; preview: string }
  | { kind: "remove" };

export const maximumCoverBytes = 4 * 1024 * 1024;
export const coverTypes = [
  "image/jpeg",
  "image/png",
  "image/webp",
  "image/avif",
];

export async function courseCoverInput(selection: CourseCoverEdit) {
  switch (selection.kind) {
    case "keep":
      return {};
    case "remove":
      return { removeCover: true };
    case "replace":
      return { coverData: await encodeCover(selection.file) };
  }
}

function encodeCover(file: File) {
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(reader.error);
    reader.onload = () => {
      if (typeof reader.result !== "string") {
        reject(new Error("Could not read the selected image"));
        return;
      }
      resolve(reader.result.slice(reader.result.indexOf(",") + 1));
    };
    reader.readAsDataURL(file);
  });
}

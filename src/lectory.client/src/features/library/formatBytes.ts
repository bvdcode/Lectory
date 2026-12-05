export function formatBytes(bytes: number, language: string) {
  const scale =
    bytes >= 1_000_000_000
      ? 1_000_000_000
      : bytes >= 1_000_000
        ? 1_000_000
        : 1_000;
  const unit =
    scale === 1_000_000_000
      ? "gigabyte"
      : scale === 1_000_000
        ? "megabyte"
        : "kilobyte";
  return new Intl.NumberFormat(language, {
    style: "unit",
    unit,
    maximumFractionDigits: 1,
  }).format(bytes / scale);
}

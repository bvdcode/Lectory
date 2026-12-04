export function formatVideoTime(ms: number) {
  const seconds = Math.floor(ms / 1000);
  const hours = Math.floor(seconds / 3600);
  return [
    ...(hours ? [String(hours)] : []),
    String(Math.floor((seconds % 3600) / 60)).padStart(hours ? 2 : 1, "0"),
    String(seconds % 60).padStart(2, "0"),
  ].join(":");
}
